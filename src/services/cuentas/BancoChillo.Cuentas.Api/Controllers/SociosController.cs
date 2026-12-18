using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Security;
using BancoChillo.Cuentas.Application.Cuentas;
using BancoChillo.Cuentas.Application.Cuentas.Consultas;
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

    [HttpGet("socios/{id:guid}")]
    [Authorize(Roles = RolesBancarios.Administracion + "," + RolesBancarios.Cajero)]
    public async Task<ActionResult<SocioDto>> Obtener(Guid id, CancellationToken ct) =>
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

    [HttpPut("socios/{id:guid}")]
    [Authorize(Roles = RolesBancarios.Administracion)]
    public async Task<ActionResult<SocioDto>> Actualizar(
        Guid id,
        ActualizarSocioRequest request,
        CancellationToken ct) =>
        Ok(await mediator.Send(new ActualizarSocioComando(
            id, request.Nombres, request.Apellidos, request.FechaNacimiento,
            request.Correo, request.Telefono), ct));

    [HttpDelete("socios/{id:guid}")]
    [Authorize(Roles = RolesBancarios.Administracion)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Desactivar(Guid id, CancellationToken ct)
    {
        await mediator.Send(new DesactivarSocioComando(id), ct);
        return NoContent();
    }

    [HttpGet("socios/{id:guid}/cuentas")]
    public async Task<ActionResult<IReadOnlyList<CuentaDto>>> ListarCuentas(Guid id, CancellationToken ct)
    {
        if (!await PuedeConsultarAsync(id, ct))
        {
            return Forbid();
        }

        return Ok(await mediator.Send(new ListarCuentasDeSocioConsulta(id), ct));
    }

    [HttpGet("{numero}/saldo")]
    public async Task<ActionResult<SaldoDto>> ObtenerSaldo(string numero, CancellationToken ct)
    {
        var cuenta = await cuentas.ObtenerPorNumeroAsync(numero, ct)
                     ?? throw new ExcepcionNoEncontrado("Cuenta", numero);

        if (!await PuedeConsultarAsync(cuenta.SocioId, ct))
        {
            return Forbid();
        }

        return Ok(await mediator.Send(new ObtenerSaldoConsulta(numero), ct));
    }

    [HttpGet("mias")]
    [Authorize(Roles = RolesBancarios.Socio)]
    public async Task<ActionResult<IReadOnlyList<CuentaDto>>> ListarMisCuentas(CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var usuarioId))
        {
            return Forbid();
        }

        var socio = await socios.ObtenerPorUsuarioIdAsync(usuarioId, ct);
        if (socio is null)
        {
            return Ok(Array.Empty<CuentaDto>());
        }

        return Ok(await mediator.Send(new ListarCuentasDeSocioConsulta(socio.Id), ct));
    }

    [HttpGet("{numero}/movimientos")]
    [ProducesResponseType(typeof(ResultadoPaginadoMovimientos), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResultadoPaginadoMovimientos>> ListarMovimientos(
        string numero,
        [FromQuery] DateTimeOffset? desde,
        [FromQuery] DateTimeOffset? hasta,
        [FromQuery] string? tipo,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanio = 20,
        CancellationToken ct = default)
    {
        var cuenta = await cuentas.ObtenerPorNumeroAsync(numero, ct)
                     ?? throw new ExcepcionNoEncontrado("Cuenta", numero);
        if (!await PuedeConsultarAsync(cuenta.SocioId, ct))
        {
            return Forbid();
        }

        return Ok(await mediator.Send(
            new ConsultarMovimientosCuentaConsulta(
                cuenta.Id, desde, hasta, tipo?.ToUpperInvariant(), pagina, tamanio),
            ct));
    }

    [HttpPut("socios/{id:guid}/usuario")]
    [Authorize(Roles = RolesBancarios.Administracion)]
    [ProducesResponseType(typeof(SocioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SocioDto>> VincularUsuario(
        Guid id,
        VincularSocioUsuarioRequest request,
        CancellationToken ct) =>
        Ok(await mediator.Send(new VincularSocioUsuarioComando(id, request.UsuarioId), ct));

    private async Task<bool> PuedeConsultarAsync(Guid socioId, CancellationToken ct)
    {
        if (User.IsInRole(RolesBancarios.Admin) ||
            User.IsInRole(RolesBancarios.SuperAdmin) ||
            User.IsInRole(RolesBancarios.Cajero))
        {
            return true;
        }

        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var usuarioId))
        {
            return false;
        }

        var socio = await socios.ObtenerPorUsuarioIdAsync(usuarioId, ct);
        return socio?.Id == socioId;
    }
}

public sealed record ActualizarSocioRequest(
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    string Correo,
    string? Telefono);

public sealed record VincularSocioUsuarioRequest(Guid UsuarioId);
