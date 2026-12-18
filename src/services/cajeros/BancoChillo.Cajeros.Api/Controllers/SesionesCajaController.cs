using System.Security.Claims;
using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Security;
using BancoChillo.Cajeros.Application.Sesiones;
using BancoChillo.Cajeros.Application.Sesiones.Comandos;
using BancoChillo.Cajeros.Application.Sesiones.Consultas;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BancoChillo.Cajeros.Api.Controllers;

[ApiController]
[Route("api/v1/cajeros")]
[Authorize]
public sealed class SesionesCajaController(ISender mediator) : ControllerBase
{
    [HttpGet("denominaciones")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DenominacionDto>>> ListarDenominaciones(CancellationToken ct) =>
        Ok(await mediator.Send(new ListarDenominacionesConsulta(), ct));

    [HttpPost("ventanillas/{id:int}/asignaciones")]
    [Authorize(Roles = RolesBancarios.Administracion + "," + RolesBancarios.SupervisorCaja)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AsignacionVentanillaDto>> Asignar(
        int id,
        AsignarVentanillaRequest request,
        CancellationToken ct)
    {
        var actorId = ObtenerUsuarioAutenticado();
        var asignacion = await mediator.Send(
            new AsignarVentanillaComando(id, request.CajeroId, actorId), ct);

        return Created($"/api/v1/cajeros/ventanillas/{id}/asignaciones", asignacion);
    }

    [HttpPost("sesiones/apertura")]
    [Authorize(Roles = RolesBancarios.Cajero)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SesionCajaDto>> Abrir(AbrirCajaRequest request, CancellationToken ct)
    {
        var cajeroId = ObtenerUsuarioAutenticado();
        var sesion = await mediator.Send(
            new AbrirCajaComando(cajeroId, request.VentanillaId, request.Desglose), ct);

        return CreatedAtAction(nameof(ObtenerActiva), sesion);
    }

    [HttpGet("sesiones/activa")]
    [Authorize(Roles = RolesBancarios.Cajero)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SesionCajaDto>> ObtenerActiva(CancellationToken ct)
    {
        var cajeroId = ObtenerUsuarioAutenticado();
        return Ok(await mediator.Send(new ObtenerSesionActivaConsulta(cajeroId), ct));
    }

    private Guid ObtenerUsuarioAutenticado()
    {
        var identificador = User.FindFirstValue("sub");
        if (Guid.TryParse(identificador, out var usuarioId))
        {
            return usuarioId;
        }

        throw new ExcepcionNoAutorizado("El token no contiene un claim sub válido.");
    }
}

public sealed record AsignarVentanillaRequest(Guid CajeroId);

public sealed record AbrirCajaRequest(int VentanillaId, IReadOnlyList<LineaDesgloseRequest> Desglose);
