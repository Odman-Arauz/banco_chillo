using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cajeros.Domain.Operaciones;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cajeros.Application.Operaciones.Comandos;

public sealed record ReversarOperacionComando(
    Guid OperacionId,
    string Motivo,
    Guid ClaveIdempotencia,
    Guid SupervisorId) : IRequest<ComprobanteOperacionDto>;

public sealed class ReversarOperacionValidador : AbstractValidator<ReversarOperacionComando>
{
    public ReversarOperacionValidador()
    {
        RuleFor(x => x.OperacionId).NotEmpty();
        RuleFor(x => x.Motivo).NotEmpty().MaximumLength(300);
        RuleFor(x => x.ClaveIdempotencia).NotEmpty();
        RuleFor(x => x.SupervisorId).NotEmpty();
    }
}

public sealed class ReversarOperacionHandler(
    IOperacionVentanillaRepositorio repositorio,
    IClienteCuentas clienteCuentas,
    TimeProvider reloj,
    IPublicadorEventos? publicadorEventos = null)
    : IRequestHandler<ReversarOperacionComando, ComprobanteOperacionDto>
{
    public Task<ComprobanteOperacionDto> Handle(ReversarOperacionComando comando, CancellationToken ct) =>
        repositorio.EjecutarEnTransaccionAsync(token => ProcesarAsync(comando, token), ct);

    private async Task<ComprobanteOperacionDto> ProcesarAsync(ReversarOperacionComando comando, CancellationToken ct)
    {
        var motivo = comando.Motivo?.Trim() ?? string.Empty;
        var existente = await repositorio.ObtenerPorClaveIdempotenciaAsync(comando.ClaveIdempotencia, ct);
        var comprobanteExistente = ObtenerComprobanteReintento(existente, comando, motivo);
        if (comprobanteExistente is not null)
        {
            return comprobanteExistente;
        }

        var original = await repositorio.ObtenerOperacionPorIdAsync(comando.OperacionId, ct)
                       ?? throw new ExcepcionNoEncontrado("Operación", comando.OperacionId);

        if (original.OperacionReversadaId.HasValue)
        {
            throw new ExcepcionDominio("No se puede reversar una operación que ya es un reverso.");
        }

        if (original.CajeroId == comando.SupervisorId)
        {
            throw new ExcepcionAutorizacionRequerida("El supervisor no puede reversar una operación que ejecutó.");
        }

        var sesion = await repositorio.ObtenerSesionParaActualizarAsync(original.SesionCajaId, ct)
                     ?? throw new ExcepcionNoEncontrado("Sesión de caja", original.SesionCajaId);

        existente = await repositorio.ObtenerPorClaveIdempotenciaAsync(comando.ClaveIdempotencia, ct);
        comprobanteExistente = ObtenerComprobanteReintento(existente, comando, motivo);
        if (comprobanteExistente is not null)
        {
            return comprobanteExistente;
        }

        if (sesion.Estado != OperacionesInternas.EstadoSesionAbierta)
        {
            throw new ExcepcionDominio("No se puede reversar una operación porque la sesión de caja no está ABIERTA.");
        }

        if (await repositorio.ExisteReversoAsync(original.Id, ct))
        {
            throw new ExcepcionConflicto("La operación ya tiene un reverso registrado.");
        }

        var tipoMovimiento = original.Tipo switch
        {
            TipoOperacionVentanilla.Deposito => OperacionesInternas.TipoMovimientoDebito,
            TipoOperacionVentanilla.Retiro => OperacionesInternas.TipoMovimientoCredito,
            _ => throw new ExcepcionDominio("Solo se pueden reversar depósitos o retiros."),
        };

        var cuenta = await clienteCuentas.ObtenerCuentaAsync(original.NumeroCuenta, ct)
                     ?? throw new ExcepcionNoEncontrado("Cuenta", original.NumeroCuenta);

        if (cuenta.Estado != OperacionesInternas.EstadoCuentaActiva)
        {
            throw new ExcepcionDominio($"La cuenta {original.NumeroCuenta} no se encuentra activa.");
        }

        if (tipoMovimiento == OperacionesInternas.TipoMovimientoDebito
            && cuenta.SaldoDisponible < original.Monto)
        {
            throw new ExcepcionDominio("Saldo insuficiente en la cuenta para devolver el depósito.");
        }

        if (tipoMovimiento == OperacionesInternas.TipoMovimientoDebito)
        {
            var (totalDepositos, totalRetiros) =
                await repositorio.ObtenerTotalesSesionAsync(original.SesionCajaId, ct);
            var saldoGaveta = CalculadorSaldoGaveta.Calcular(sesion.SaldoInicial, totalDepositos, totalRetiros);
            if (saldoGaveta < original.Monto)
            {
                throw new ExcepcionDominio("Efectivo insuficiente en la gaveta para reversar el depósito.");
            }
        }

        var ahora = reloj.GetUtcNow();
        var operacion = OperacionVentanilla.CrearReverso(
            original,
            comando.ClaveIdempotencia,
            comando.SupervisorId,
            motivo,
            OperacionesInternas.GenerarComprobante("REV", ahora, comando.ClaveIdempotencia),
            ahora);

        await clienteCuentas.RegistrarMovimientoAsync(
            original.NumeroCuenta,
            new SolicitudMovimientoCuenta(
                tipoMovimiento,
                original.Monto,
                $"Reverso: {motivo}",
                OperacionesInternas.OrigenVentanilla,
                comando.ClaveIdempotencia),
            ct);

        repositorio.AgregarOperacion(operacion);
        publicadorEventos?.Encolar(
            operacion.Id,
            "cajeros.operacion.reversada",
            new
            {
                operacionId = operacion.Id,
                operacionOriginalId = original.Id,
                tipoOriginal = original.Tipo,
                tipoReverso = operacion.Tipo,
                monto = operacion.Monto,
                cuenta = ComprobanteOperacionDto.EnmascararCuenta(operacion.NumeroCuenta),
                motivoReverso = operacion.MotivoReverso,
            },
            comando.SupervisorId,
            ahora);

        await repositorio.GuardarCambiosAsync(ct);
        return ComprobanteOperacionDto.DesdeEntidad(operacion);
    }

    private static ComprobanteOperacionDto? ObtenerComprobanteReintento(
        OperacionVentanilla? existente,
        ReversarOperacionComando comando,
        string motivo)
    {
        if (existente is null)
        {
            return null;
        }

        if (!existente.CoincideConReverso(comando.OperacionId, comando.SupervisorId, motivo))
        {
            throw new ExcepcionConflicto("La clave de idempotencia ya fue utilizada con otros datos.");
        }

        return ComprobanteOperacionDto.DesdeEntidad(existente);
    }
}
