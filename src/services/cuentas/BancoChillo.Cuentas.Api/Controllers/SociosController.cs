using System.IdentityModel.Tokens.Jwt;
using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Security;
using BancoChillo.Cuentas.Application.Cuentas;
using BancoChillo.Cuentas.Application.Socios;
using BancoChillo.Cuentas.Application.Socios.Comandos;
using BancoChillo.Cuentas.Application.Socios.Consultas;
using BancoChillo.Cuentas.Domain.Cuentas;
using BancoChillo.Cuentas.Domain.Socios;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BancoChillo.Cuentas.Api.Controllers;

[ApiController]
[Route("api/v1/cuentas")]
[Authorize]
public sealed class SociosController(
    ISender mediator,
    ISocioRepositorio socios,
    ICuentaRepositorio cuentas) : ControllerBase
{
    [HttpGet("socios")]
    [Authorize(Roles = RolesBancarios.Administracion + "," + RolesBancarios.Cajero)]
    public async Task<ActionResult<ResultadoPaginadoSocios>> Listar(
        [FromQuery] string? busqueda,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanio = 20,
        CancellationToken ct = default) =>
        Ok(await mediator.Send(new ListarSociosConsulta(busqueda, pagina, tamanio), ct));

    [HttpGet("socios/{id:int}")]
    [Authorize(Roles = RolesBancarios.Administracion + "," + RolesBancarios.Cajero)]
    public async Task<ActionResult<SocioDto>> Obtener(int id, CancellationToken ct) =>
        Ok(await mediator.Send(new ObtenerSocioConsulta(id), ct));

    [HttpPost("socios")]
    [Authorize(Roles = RolesBancarios.Administracion + "," + RolesBancarios.Cajero)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SocioDto>> Crear(CrearSocioComando comando, CancellationToken ct)
    {
        var socio = await mediator.Send(comando, ct);
        return CreatedAtAction(nameof(Obtener), new { id = socio.Id }, socio);
    }

    [HttpPut("socios/{id:int}")]
    [Authorize(Roles = RolesBancarios.Administracion)]
    public async Task<ActionResult<SocioDto>> Actualizar(
        int id,
        ActualizarSocioRequest request,
        CancellationToken ct) =>
        Ok(await mediator.Send(new ActualizarSocioComando(
            id, request.Nombres, request.Apellidos, request.FechaNacimiento,
            request.Email, request.Telefono, request.Direccion), ct));

    [HttpDelete("socios/{id:int}")]
    [Authorize(Roles = RolesBancarios.Administracion)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Desactivar(int id, CancellationToken ct)
    {
        await mediator.Send(new DesactivarSocioComando(id), ct);
        return NoContent();
    }

    [HttpGet("socios/{id:int}/cuentas")]
    public async Task<ActionResult<IReadOnlyList<CuentaDto>>> ListarCuentas(int id, CancellationToken ct)
    {
        await ValidarPropietarioOPersonalAsync(id, ct);
        return Ok(await mediator.Send(new ListarCuentasDeSocioConsulta(id), ct));
    }

    [HttpGet("{numero}/saldo")]
    public async Task<ActionResult<SaldoDto>> ObtenerSaldo(string numero, CancellationToken ct)
    {
        var cuenta = await cuentas.ObtenerPorNumeroAsync(numero, ct)
                     ?? throw new ExcepcionNoEncontrado("Cuenta", numero);

        await ValidarPropietarioOPersonalAsync(cuenta.SocioId, ct);
        return Ok(await mediator.Send(new ObtenerSaldoConsulta(numero), ct));
    }

    private async Task ValidarPropietarioOPersonalAsync(int socioId, CancellationToken ct)
    {
        if (User.IsInRole(RolesBancarios.Administracion) ||
            User.IsInRole(RolesBancarios.Admin) ||
            User.IsInRole(RolesBancarios.SuperAdmin) ||
            User.IsInRole(RolesBancarios.Cajero))
        {
            return;
        }

        var sub = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                  ?? User.FindFirst("sub")?.Value;
        if (!Guid.TryParse(sub, out var usuarioId))
        {
            throw new ExcepcionNoAutorizado();
        }

        var socio = await socios.ObtenerPorUsuarioIdAsync(usuarioId, ct)
                    ?? throw new ExcepcionNoAutorizado();
        if (socio.Id != socioId)
        {
            throw new ExcepcionNoAutorizado();
        }
    }
}

public sealed record ActualizarSocioRequest(
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    string? Email,
    string? Telefono,
    string? Direccion);
