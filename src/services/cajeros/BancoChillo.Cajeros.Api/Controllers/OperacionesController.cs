using System.Security.Claims;
using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Security;
using BancoChillo.Cajeros.Application.Operaciones;
using BancoChillo.Cajeros.Application.Operaciones.Comandos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BancoChillo.Cajeros.Api.Controllers;

/// <summary>
/// Operaciones de ventanilla: depósitos en efectivo, retiros y autorizaciones digitales de supervisor.
/// </summary>
[ApiController]
[Route("api/v1/cajeros/operaciones")]
[Authorize]
public sealed class OperacionesController(ISender mediator) : ControllerBase
{
    /// <summary>
    /// Registra un depósito en efectivo sobre una sesión de caja abierta y acredita la cuenta en el servicio Cuentas.
    /// </summary>
    /// <remarks>
    /// Requiere el encabezado obligatorio <c>Idempotency-Key</c> con formato UUID.
    /// Si el monto supera USD 5,000.00 debe incluirse <c>declaracionOrigenFondos</c>.
    /// </remarks>
    [HttpPost("deposito")]
    [Authorize(Roles = RolesBancarios.Cajero)]
    [ProducesResponseType(typeof(ComprobanteOperacionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ComprobanteOperacionDto>> RegistrarDeposito(
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        [FromBody] RegistrarDepositoRequest request,
        CancellationToken ct)
    {
        var claveIdempotencia = ParsearClaveIdempotencia(idempotencyKey);
        var cajeroId = ObtenerUsuarioId();

        var comprobante = await mediator.Send(
            new RegistrarDepositoComando(
                request.SesionCajaId,
                request.NumeroCuenta,
                request.Monto,
                claveIdempotencia,
                cajeroId,
                request.Referencia,
                request.DeclaracionOrigenFondos),
            ct);

        return StatusCode(StatusCodes.Status201Created, comprobante);
    }

    /// <summary>
    /// Registra un retiro de efectivo validando identidad del titular, saldo disponible y efectivo en gaveta.
    /// </summary>
    /// <remarks>
    /// Requiere el encabezado obligatorio <c>Idempotency-Key</c> con formato UUID.
    /// Para retiros iguales o superiores a USD 2,000.00 se exige <c>autorizacionId</c> emitido previamente por un supervisor.
    /// </remarks>
    [HttpPost("retiro")]
    [Authorize(Roles = RolesBancarios.Cajero)]
    [ProducesResponseType(typeof(ComprobanteOperacionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ComprobanteOperacionDto>> RegistrarRetiro(
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        [FromBody] RegistrarRetiroRequest request,
        CancellationToken ct)
    {
        var claveIdempotencia = ParsearClaveIdempotencia(idempotencyKey);
        var cajeroId = ObtenerUsuarioId();

        var comprobante = await mediator.Send(
            new RegistrarRetiroComando(
                request.SesionCajaId,
                request.NumeroCuenta,
                request.Monto,
                request.CedulaTitular,
                claveIdempotencia,
                cajeroId,
                request.AutorizacionId,
                request.Referencia),
            ct);

        return StatusCode(StatusCodes.Status201Created, comprobante);
    }

    /// <summary>
    /// Emite una autorización digital de un solo uso (vigencia 5 minutos) para un retiro de alto valor.
    /// </summary>
    [HttpPost("autorizaciones")]
    [Authorize(Roles = RolesBancarios.SupervisorCaja)]
    [ProducesResponseType(typeof(AutorizacionRetiroDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AutorizacionRetiroDto>> AutorizarRetiro(
        [FromBody] AutorizarRetiroRequest request,
        CancellationToken ct)
    {
        var supervisorId = ObtenerUsuarioId();

        var autorizacion = await mediator.Send(
            new AutorizarRetiroComando(
                request.SesionCajaId,
                request.NumeroCuenta,
                request.Monto,
                supervisorId),
            ct);

        return StatusCode(StatusCodes.Status201Created, autorizacion);
    }

    private static Guid ParsearClaveIdempotencia(string? idempotencyKey)
    {
        if (!Guid.TryParse(idempotencyKey, out var clave) || clave == Guid.Empty)
        {
            throw new ExcepcionValidacion(new Dictionary<string, string[]>
            {
                ["Idempotency-Key"] = ["El encabezado Idempotency-Key es obligatorio y debe ser un UUID válido."],
            });
        }

        return clave;
    }

    private Guid ObtenerUsuarioId()
    {
        var valorSub = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(valorSub, out var usuarioId) || usuarioId == Guid.Empty)
        {
            throw new ExcepcionNoAutorizado("El token no contiene una identidad de usuario válida.");
        }

        return usuarioId;
    }
}

public sealed record RegistrarDepositoRequest(
    Guid SesionCajaId,
    string NumeroCuenta,
    decimal Monto,
    string? Referencia,
    DeclaracionOrigenFondosDto? DeclaracionOrigenFondos);

public sealed record RegistrarRetiroRequest(
    Guid SesionCajaId,
    string NumeroCuenta,
    decimal Monto,
    string CedulaTitular,
    Guid? AutorizacionId,
    string? Referencia);

public sealed record AutorizarRetiroRequest(
    Guid SesionCajaId,
    string NumeroCuenta,
    decimal Monto);
