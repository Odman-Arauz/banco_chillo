using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Security;
using BancoChillo.Cuentas.Application.Cuentas;
using BancoChillo.Cuentas.Application.Cuentas.Comandos;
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

    [HttpGet("{numero}")]
    [Authorize(Roles = "ROLE_SERVICIO")]
    public async Task<ActionResult<CuentaServicioDto>> ObtenerParaServicio(string numero, CancellationToken ct)
    {
        var cuenta = await cuentas.ObtenerPorNumeroAsync(numero, ct)
                     ?? throw new ExcepcionNoEncontrado("Cuenta", numero);
        var socio = await socios.ObtenerPorIdAsync(cuenta.SocioId, ct)
                    ?? throw new ExcepcionNoEncontrado("Socio", cuenta.SocioId);

        return Ok(new CuentaServicioDto(
            cuenta.Numero,
            cuenta.Estado,
            cuenta.TipoCuenta.Codigo,
            cuenta.SaldoDisponible,
            $"{socio.Nombres} {socio.Apellidos}",
            socio.Identificacion));
    }

    [HttpPost("{numero}/movimientos")]
    [Authorize(Roles = "ROLE_SERVICIO")]
    [ProducesResponseType(typeof(MovimientoCuentaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(MovimientoCuentaDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<MovimientoCuentaDto>> RegistrarMovimiento(
        string numero,
        RegistrarMovimientoCuentaRequest solicitud,
        CancellationToken ct)
    {
        var resultado = await mediator.Send(new RegistrarMovimientoCuentaComando(
            numero,
            solicitud.Tipo,
            solicitud.Monto,
            solicitud.Referencia,
            solicitud.Origen,
            solicitud.IdOperacionOrigen), ct);

        return resultado.EsReintento
            ? Ok(resultado.Movimiento)
            : StatusCode(StatusCodes.Status201Created, resultado.Movimiento);
    }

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

public sealed record RegistrarMovimientoCuentaRequest(
    string Tipo,
    decimal Monto,
    string Referencia,
    string Origen,
    Guid IdOperacionOrigen);
