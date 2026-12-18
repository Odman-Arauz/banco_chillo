using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cajeros.Domain.Operaciones;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cajeros.Application.Operaciones.Comandos;

public sealed record RegistrarDepositoComando(
    Guid SesionCajaId,
    string NumeroCuenta,
    decimal Monto,
    Guid ClaveIdempotencia,
    Guid CajeroId,
    string? Referencia,
    DeclaracionOrigenFondosDto? DeclaracionOrigenFondos) : IRequest<ComprobanteOperacionDto>;

public sealed class RegistrarDepositoValidador : AbstractValidator<RegistrarDepositoComando>
{
    public RegistrarDepositoValidador()
    {
        RuleFor(x => x.SesionCajaId).NotEmpty();
        RuleFor(x => x.NumeroCuenta).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ClaveIdempotencia).NotEmpty();
        RuleFor(x => x.CajeroId).NotEmpty();
        RuleFor(x => x.Monto)
            .GreaterThan(0).WithMessage("El monto debe ser mayor a cero.")
            .Must(m => decimal.Round(m, 2) == m).WithMessage("El monto no puede tener más de dos decimales.");
        RuleFor(x => x.Referencia).MaximumLength(100);

        When(x => x.DeclaracionOrigenFondos is not null, () =>
        {
            RuleFor(x => x.DeclaracionOrigenFondos!.OrigenFondos).NotEmpty().MaximumLength(120);
            RuleFor(x => x.DeclaracionOrigenFondos!.ActividadEconomica).NotEmpty().MaximumLength(120);
            RuleFor(x => x.DeclaracionOrigenFondos!.Observacion).MaximumLength(250);
        });
    }
}

public sealed class RegistrarDepositoHandler(
    IOperacionVentanillaRepositorio repositorio,
    IClienteCuentas clienteCuentas,
    TimeProvider reloj,
    IPublicadorEventos? publicadorEventos = null) : IRequestHandler<RegistrarDepositoComando, ComprobanteOperacionDto>
{
    public Task<ComprobanteOperacionDto> Handle(RegistrarDepositoComando comando, CancellationToken ct) =>
        repositorio.EjecutarEnTransaccionAsync(ctTx => ProcesarDepositoAsync(comando, ctTx), ct);

    private async Task<ComprobanteOperacionDto> ProcesarDepositoAsync(RegistrarDepositoComando comando, CancellationToken ct)
    {
        var numeroCuenta = comando.NumeroCuenta.Trim();
        var declaracionJson = OperacionesInternas.SerializarDeclaracion(comando.DeclaracionOrigenFondos);

        // 1. Idempotencia: misma clave devuelve mismo comprobante o 409 si los datos cambiaron.
        var existente = await repositorio.ObtenerPorClaveIdempotenciaAsync(comando.ClaveIdempotencia, ct);
        if (existente is not null)
        {
            if (!existente.CoincideCon(
                    TipoOperacionVentanilla.Deposito,
                    comando.SesionCajaId,
                    numeroCuenta,
                    comando.Monto,
                    comando.Referencia,
                    null,
                    declaracionJson))
            {
                throw new ExcepcionConflicto("La clave de idempotencia ya fue utilizada con otros datos.");
            }

            return ComprobanteOperacionDto.DesdeEntidad(existente);
        }

        // 2. Bloqueo pesimista sobre la sesión (SELECT ... FOR UPDATE).
        var sesion = await repositorio.ObtenerSesionParaActualizarAsync(comando.SesionCajaId, ct)
                     ?? throw new ExcepcionNoEncontrado("Sesión de caja", comando.SesionCajaId);

        if (sesion.CajeroId != comando.CajeroId)
        {
            throw new ExcepcionAutorizacionRequerida("La sesión de caja no pertenece al cajero autenticado.");
        }

        if (sesion.Estado != OperacionesInternas.EstadoSesionAbierta)
        {
            throw new ExcepcionDominio("La sesión de caja no está ABIERTA.");
        }

        // 3. Regla UAFE antes de acreditar la cuenta.
        var limiteSinDeclaracion = await repositorio.ObtenerLimiteOperacionAsync(
                                       OperacionesInternas.RolCajero,
                                       TipoOperacionVentanilla.Deposito,
                                       ct)
                                   ?? OperacionesInternas.LimiteSinDeclaracionDepositoPorDefecto;

        if (comando.Monto > limiteSinDeclaracion && string.IsNullOrWhiteSpace(declaracionJson))
        {
            throw new ExcepcionDominio(
                $"Los depósitos superiores a USD {limiteSinDeclaracion:N2} requieren declaración de origen lícito de fondos.");
        }

        // 4. Verificación de cuenta activa en el servicio de Cuentas.
        var cuenta = await clienteCuentas.ObtenerCuentaAsync(numeroCuenta, ct)
                     ?? throw new ExcepcionNoEncontrado("Cuenta", numeroCuenta);

        if (cuenta.Estado != OperacionesInternas.EstadoCuentaActiva)
        {
            throw new ExcepcionDominio($"La cuenta {numeroCuenta} no se encuentra activa.");
        }

        // 5. Acreditación idempotente en Cuentas usando ClaveIdempotencia como idOperacionOrigen.
        await clienteCuentas.RegistrarMovimientoAsync(
            numeroCuenta,
            new SolicitudMovimientoCuenta(
                OperacionesInternas.TipoMovimientoCredito,
                comando.Monto,
                OperacionesInternas.ReferenciaParaCuenta(comando.Referencia, "Depósito en ventanilla"),
                OperacionesInternas.OrigenVentanilla,
                comando.ClaveIdempotencia),
            ct);

        // 6. Registro inmutable local y emisión de comprobante.
        var ahora = reloj.GetUtcNow();
        var comprobante = OperacionesInternas.GenerarComprobante("DEP", ahora, comando.ClaveIdempotencia);
        var operacion = OperacionVentanilla.RegistrarDeposito(
            comando.SesionCajaId,
            numeroCuenta,
            comando.Monto,
            comando.ClaveIdempotencia,
            comando.CajeroId,
            comando.Referencia,
            comprobante,
            declaracionJson,
            ahora,
            limiteSinDeclaracion);

        repositorio.AgregarOperacion(operacion);
        publicadorEventos?.Encolar(
            operacion.Id,
            "cajeros.deposito.registrado",
            new
            {
                operacionId = operacion.Id,
                monto = operacion.Monto,
                cuenta = ComprobanteOperacionDto.EnmascararCuenta(operacion.NumeroCuenta),
                socioUsuarioId = (Guid?)null,
            },
            comando.CajeroId,
            ahora);
        await repositorio.GuardarCambiosAsync(ct);

        return ComprobanteOperacionDto.DesdeEntidad(operacion);
    }
}
