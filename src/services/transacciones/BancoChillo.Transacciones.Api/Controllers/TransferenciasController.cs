using BancoChillo.BuildingBlocks.Security;
using BancoChillo.Transacciones.Application.Transferencias;
using BancoChillo.Transacciones.Application.Transferencias.Comandos;
using BancoChillo.Transacciones.Application.Transferencias.Consultas;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BancoChillo.Transacciones.Api.Controllers;

[ApiController]
[Route("api/v1/transacciones/transferencias")]
[Authorize]
public sealed class TransferenciasController(ISender mediator) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = RolesBancarios.Socio)]
    [ProducesResponseType(typeof(TransferenciaRespuestaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(TransferenciaRespuestaDto), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Realizar(
        [FromHeader(Name = "Idempotency-Key")] string? claveIdempotencia,
        RealizarTransferenciaRequest request,
        CancellationToken ct)
    {
        if (!Guid.TryParse(claveIdempotencia, out var clave) || clave == Guid.Empty)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Idempotency-Key inválida",
                Detail = "Debe enviar una clave UUID no vacía.",
                Instance = HttpContext.Request.Path,
            });
        }

        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var usuarioId))
        {
            return Forbid();
        }

        var correlacionId = ObtenerCorrelacionId();
        Response.Headers["X-Correlacion-Id"] = correlacionId.ToString();
        try
        {
            var resultado = await mediator.Send(
                new RealizarTransferenciaComando(
                    clave,
                    request.CuentaOrigen ?? string.Empty,
                    request.CuentaDestino ?? string.Empty,
                    request.Tipo?.ToUpperInvariant() ?? string.Empty,
                    request.Monto,
                    request.Concepto ?? string.Empty,
                    usuarioId,
                    correlacionId,
                    null),
                ct);
            return StatusCode(resultado.CodigoHttp, resultado.Respuesta);
        }
        catch (ExcepcionUsuarioSinPermiso)
        {
            return Forbid();
        }
        catch (ExcepcionServicioNoDisponible excepcion)
        {
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Servicio temporalmente no disponible",
                detail: excepcion.Message);
        }
    }

    [HttpGet]
    [Authorize(Roles = RolesBancarios.Socio)]
    [ProducesResponseType(typeof(ResultadoPaginadoTransferencias), StatusCodes.Status200OK)]
    public async Task<ActionResult<ResultadoPaginadoTransferencias>> ListarPropias(
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanio = 20,
        CancellationToken ct = default)
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var usuarioId))
        {
            return Forbid();
        }

        return Ok(await mediator.Send(new ListarTransferenciasConsulta(usuarioId, pagina, tamanio), ct));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = RolesBancarios.Socio + "," + RolesBancarios.Administracion)]
    [ProducesResponseType(typeof(TransferenciaRespuestaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TransferenciaRespuestaDto>> Obtener(
        Guid id,
        CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var usuarioId))
        {
            return Forbid();
        }

        return Ok(await mediator.Send(
            new ObtenerTransferenciaConsulta(id, usuarioId, EsAdministracion()),
            ct));
    }

    private Guid ObtenerCorrelacionId() =>
        Guid.TryParse(Request.Headers["X-Correlacion-Id"], out var correlacionId) &&
        correlacionId != Guid.Empty
            ? correlacionId
            : Guid.NewGuid();

    private bool EsAdministracion() =>
        User.IsInRole(RolesBancarios.Admin) || User.IsInRole(RolesBancarios.SuperAdmin);
}

public sealed record RealizarTransferenciaRequest(
    string CuentaOrigen,
    string CuentaDestino,
    string Tipo,
    decimal Monto,
    string Concepto);
