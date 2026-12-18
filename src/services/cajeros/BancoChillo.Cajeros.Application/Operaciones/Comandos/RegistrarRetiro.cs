using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cajeros.Domain.Operaciones;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cajeros.Application.Operaciones.Comandos;

public sealed record RegistrarRetiroComando(
    Guid SesionCajaId,
    string NumeroCuenta,
    decimal Monto,
    string CedulaTitular,
    Guid ClaveIdempotencia,
    Guid CajeroId,
    Guid? AutorizacionId,
    string? Referencia) : IRequest<ComprobanteOperacionDto>;

public sealed class RegistrarRetiroValidador : AbstractValidator<RegistrarRetiroComando>
{
    public RegistrarRetiroValidador()
    {
        RuleFor(x => x.SesionCajaId).NotEmpty();
        RuleFor(x => x.NumeroCuenta).NotEmpty().MaximumLength(20);
        RuleFor(x => x.ClaveIdempotencia).NotEmpty();
        RuleFor(x => x.CajeroId).NotEmpty();
        RuleFor(x => x.Monto)
            .GreaterThan(0).WithMessage("El monto debe ser mayor a cero.")
            .Must(m => decimal.Round(m, 2) == m).WithMessage("El monto no puede tener más de dos decimales.");
        RuleFor(x => x.CedulaTitular)
            .NotEmpty().WithMessage("La cédula del titular es obligatoria.")
            .Matches(@"^\d{10}$").WithMessage("La cédula del titular debe tener 10 dígitos.");
        RuleFor(x => x.Referencia).MaximumLength(100);
    }
}

public sealed class RegistrarRetiroHandler(
    IOperacionVentanillaRepositorio repositorio,
    IClienteCuentas clienteCuentas,
    TimeProvider reloj,
    IPublicadorEventos? publicadorEventos = null) : IRequestHandler<RegistrarRetiroComando, ComprobanteOperacionDto>
{
    public Task<ComprobanteOperacionDto> Handle(RegistrarRetiroComando comando, CancellationToken ct) =>
        repositorio.EjecutarEnTransaccionAsync(ctTx => ProcesarRetiroAsync(comando, ctTx), ct);

    private async Task<ComprobanteOperacionDto> ProcesarRetiroAsync(RegistrarRetiroComando comando, CancellationToken ct)
    {
        var numeroCuenta = comando.NumeroCuenta.Trim();
        var cedulaTitular = comando.CedulaTitular.Trim();

        // 1. Idempotencia.
        var existente = await repositorio.ObtenerPorClaveIdempotenciaAsync(comando.ClaveIdempotencia, ct);
        if (existente is not null)
        {
            if (!existente.CoincideCon(
                    TipoOperacionVentanilla.Retiro,
                    comando.SesionCajaId,
                    numeroCuenta,
                    comando.Monto,
                    comando.Referencia,
                    comando.AutorizacionId,
                    null))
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

        // 3. Consulta cuenta, valida titular y saldo disponible.
        var cuenta = await clienteCuentas.ObtenerCuentaAsync(numeroCuenta, ct)
                     ?? throw new ExcepcionNoEncontrado("Cuenta", numeroCuenta);

        if (cuenta.Estado != OperacionesInternas.EstadoCuentaActiva)
        {
            throw new ExcepcionDominio($"La cuenta {numeroCuenta} no se encuentra activa.");
        }

        if (!string.Equals(cuenta.IdentificacionTitular.Trim(), cedulaTitular, StringComparison.Ordinal))
        {
            throw new ExcepcionDominio("La cédula ingresada no corresponde al titular de la cuenta.");
        }

        if (cuenta.SaldoDisponible < comando.Monto)
        {
            throw new ExcepcionDominio("Saldo insuficiente en la cuenta para realizar el retiro.");
        }

        // 4. Efectivo disponible en gaveta.
        var (totalDepositos, totalRetiros) = await repositorio.ObtenerTotalesSesionAsync(comando.SesionCajaId, ct);
        var saldoGaveta = CalculadorSaldoGaveta.Calcular(sesion.SaldoInicial, totalDepositos, totalRetiros);
        if (saldoGaveta < comando.Monto)
        {
            throw new ExcepcionDominio("Efectivo insuficiente en la gaveta del cajero.");
        }

        // 5. Umbral de ROLE_CAJERO y validación de autorización de supervisor.
        var limiteAutonomo = await repositorio.ObtenerLimiteOperacionAsync(
                                 OperacionesInternas.RolCajero,
                                 TipoOperacionVentanilla.Retiro,
                                 ct)
                             ?? OperacionesInternas.LimiteAutonomoRetiroPorDefecto;

        var ahora = reloj.GetUtcNow();
        var requiereAutorizacion = comando.Monto > limiteAutonomo;
        Guid? supervisorId = null;
        Guid? autorizacionId = null;

        if (requiereAutorizacion)
        {
            if (comando.AutorizacionId is null || comando.AutorizacionId == Guid.Empty)
            {
                var mensaje = limiteAutonomo == OperacionesInternas.LimiteAutonomoRetiroPorDefecto
                    ? "Se requiere autorización del Supervisor para retiros de $2,000 USD o superiores."
                    : $"Se requiere autorización del Supervisor para retiros superiores a USD {limiteAutonomo:N2}.";
                throw new ExcepcionAutorizacionRequerida(mensaje);
            }

            var autorizacion = await repositorio.ObtenerAutorizacionAsync(comando.AutorizacionId.Value, ct);
            if (autorizacion is null || !autorizacion.EsValidaPara(comando.SesionCajaId, numeroCuenta, comando.Monto, ahora))
            {
                throw new ExcepcionAutorizacionRequerida(
                    "La autorización de supervisor no es válida para esta operación o ha expirado.");
            }

            if (await repositorio.AutorizacionYaUtilizadaAsync(autorizacion.Id, ct))
            {
                throw new ExcepcionAutorizacionRequerida("La autorización de supervisor ya fue utilizada.");
            }

            supervisorId = autorizacion.SupervisorId;
            autorizacionId = autorizacion.Id;
        }

        // 6. Débito idempotente en Cuentas.
        await clienteCuentas.RegistrarMovimientoAsync(
            numeroCuenta,
            new SolicitudMovimientoCuenta(
                OperacionesInternas.TipoMovimientoDebito,
                comando.Monto,
                OperacionesInternas.ReferenciaParaCuenta(comando.Referencia, "Retiro en ventanilla"),
                OperacionesInternas.OrigenVentanilla,
                comando.ClaveIdempotencia),
            ct);

        // 7. Registro inmutable local y emisión de comprobante.
        var comprobante = OperacionesInternas.GenerarComprobante("RET", ahora, comando.ClaveIdempotencia);
        var operacion = OperacionVentanilla.RegistrarRetiro(
            comando.SesionCajaId,
            numeroCuenta,
            comando.Monto,
            comando.ClaveIdempotencia,
            comando.CajeroId,
            comando.Referencia,
            comprobante,
            requiereAutorizacion,
            supervisorId,
            autorizacionId,
            ahora);

        repositorio.AgregarOperacion(operacion);
        publicadorEventos?.Encolar(
            operacion.Id,
            "cajeros.retiro.registrado",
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
