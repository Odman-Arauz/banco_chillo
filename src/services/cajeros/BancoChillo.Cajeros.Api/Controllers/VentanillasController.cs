using BancoChillo.BuildingBlocks.Security;
using BancoChillo.Cajeros.Application.Ventanillas;
using BancoChillo.Cajeros.Application.Ventanillas.Comandos;
using BancoChillo.Cajeros.Application.Ventanillas.Consultas;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BancoChillo.Cajeros.Api.Controllers;

[ApiController]
[Route("api/v1/cajeros")]
[Authorize]
public sealed class VentanillasController(ISender mediator) : ControllerBase
{
    [HttpGet("agencias/{agenciaId:int}/ventanillas")]
    public async Task<ActionResult<IReadOnlyList<VentanillaDto>>> ListarPorAgencia(int agenciaId, CancellationToken ct) =>
        Ok(await mediator.Send(new ListarVentanillasConsulta(agenciaId), ct));

    [HttpGet("ventanillas/{id:int}")]
    public async Task<ActionResult<VentanillaDto>> Obtener(int id, CancellationToken ct) =>
        Ok(await mediator.Send(new ObtenerVentanillaConsulta(id), ct));

    [HttpPost("ventanillas")]
    [Authorize(Roles = RolesBancarios.Administracion)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<VentanillaDto>> Crear(CrearVentanillaComando comando, CancellationToken ct)
    {
        var ventanilla = await mediator.Send(comando, ct);
        return CreatedAtAction(nameof(Obtener), new { id = ventanilla.Id }, ventanilla);
    }

    [HttpPut("ventanillas/{id:int}")]
    [Authorize(Roles = RolesBancarios.Administracion)]
    public async Task<ActionResult<VentanillaDto>> Actualizar(int id, ActualizarVentanillaRequest request, CancellationToken ct) =>
        Ok(await mediator.Send(new ActualizarVentanillaComando(id, request.Tipo), ct));

    [HttpDelete("ventanillas/{id:int}")]
    [Authorize(Roles = RolesBancarios.Administracion)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Desactivar(int id, CancellationToken ct)
    {
        await mediator.Send(new DesactivarVentanillaComando(id), ct);
        return NoContent();
    }
}

public sealed record ActualizarVentanillaRequest(string Tipo);