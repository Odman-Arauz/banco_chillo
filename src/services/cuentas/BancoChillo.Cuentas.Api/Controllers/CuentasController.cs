using BancoChillo.BuildingBlocks.Security;
using BancoChillo.Cuentas.Application.Cuentas.Comandos;
using BancoChillo.Cuentas.Application.Cuentas.Consultas;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BancoChillo.Cuentas.Api.Controllers;

[ApiController]
[Route("api/v1/cuentas")]
[Authorize]
public sealed class CuentasController(ISender mediator) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = RolesBancarios.Administracion + "," + RolesBancarios.Cajero)]
    [ProducesResponseType(typeof(CuentaAbiertaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<CuentaAbiertaDto>> Abrir(AbrirCuentaComando comando, CancellationToken ct)
    {
        var cuenta = await mediator.Send(comando, ct);
        return CreatedAtAction(nameof(Obtener), new { numero = cuenta.Numero }, cuenta);
    }

    [HttpGet("{numero}")]
    [Authorize(Roles = RolesBancarios.Administracion + "," + RolesBancarios.Cajero + "," + RolesBancarios.Servicio)]
    [ProducesResponseType(typeof(CuentaConTitularDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CuentaConTitularDto>> Obtener(string numero, CancellationToken ct) =>
        Ok(await mediator.Send(new ObtenerCuentaConsulta(numero), ct));

    [HttpPost("{numero}/movimientos")]
    [Authorize(Roles = RolesBancarios.Servicio)]
    [ProducesResponseType(typeof(MovimientoRespuesta), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(MovimientoRespuesta), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<MovimientoRespuesta>> RegistrarMovimiento(
        string numero,
        RegistrarMovimientoRequest request,
        CancellationToken ct)
    {
        var resultado = await mediator.Send(
            new RegistrarMovimientoComando(
                numero,
                request.Tipo,
                request.Monto,
                request.Referencia,
                request.Origen,
                request.IdOperacionOrigen),
            ct);
        var respuesta = new MovimientoRespuesta(
            resultado.MovimientoId,
            resultado.SaldoResultante,
            resultado.SocioUsuarioId);

        return resultado.EsRepetido
            ? Ok(respuesta)
            : StatusCode(StatusCodes.Status201Created, respuesta);
    }

    [HttpPost("transferencias-internas")]
    [Authorize(Roles = RolesBancarios.Servicio)]
    [ProducesResponseType(typeof(TransferenciaInternaRespuesta), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<TransferenciaInternaRespuesta>> RegistrarTransferenciaInterna(
        TransferenciaInternaRequest request,
        CancellationToken ct)
    {
        var resultado = await mediator.Send(
            new RegistrarTransferenciaInternaComando(
                request.NumeroOrigen,
                request.NumeroDestino,
                request.Monto,
                request.IdOperacionOrigen),
            ct);
        return Ok(new TransferenciaInternaRespuesta(
            resultado.MovimientoDebitoId,
            resultado.SaldoOrigen,
            resultado.MovimientoCreditoId,
            resultado.SaldoDestino,
            resultado.SocioUsuarioIdOrigen,
            resultado.SocioUsuarioIdDestino,
            resultado.EsRepetido));
    }
}

public sealed record RegistrarMovimientoRequest(
    string Tipo,
    decimal Monto,
    string Referencia,
    string Origen,
    Guid IdOperacionOrigen);

public sealed record MovimientoRespuesta(Guid MovimientoId, decimal SaldoResultante, Guid? SocioUsuarioId);

public sealed record TransferenciaInternaRequest(
    string NumeroOrigen,
    string NumeroDestino,
    decimal Monto,
    Guid IdOperacionOrigen);

public sealed record TransferenciaInternaRespuesta(
    Guid MovimientoDebitoId,
    decimal SaldoOrigen,
    Guid MovimientoCreditoId,
    decimal SaldoDestino,
    Guid? SocioUsuarioIdOrigen,
    Guid? SocioUsuarioIdDestino,
    bool EsRepetido);
