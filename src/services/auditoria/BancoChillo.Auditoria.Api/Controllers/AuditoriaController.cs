using BancoChillo.Auditoria.Application.Registros;
using BancoChillo.Auditoria.Application.Registros.Comandos;
using BancoChillo.Auditoria.Application.Registros.Consultas;
using BancoChillo.BuildingBlocks.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BancoChillo.Auditoria.Api.Controllers;

/// <summary>
/// API REST del microservicio de Auditoría Inmutable (SPEC-0009).
/// Expone registro temporal (reemplazado luego por RabbitMQ), consulta paginada y verificación de integridad.
/// </summary>
[ApiController]
[Route("api/v1/auditoria")]
[Authorize]
public sealed class AuditoriaController(ISender mediator) : ControllerBase
{
    // ROLE_AUDITOR aún está en PR #37 de Auth; se define localmente hasta que se fusione en BuildingBlocks.
    private const string RolAuditor = "ROLE_AUDITOR";
    private const string RolesConsultaAuditoria = RolesBancarios.SuperAdmin + "," + RolAuditor;

    /// <summary>Registra un nuevo evento en la bitácora inmutable (endpoint temporal de Semana 5).</summary>
    [HttpPost("registros")]
    [Authorize(Roles = RolesBancarios.Administracion)]
    [ProducesResponseType(typeof(RegistroAuditoriaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistroAuditoriaDto>> Registrar(
        RegistrarEventoComando comando,
        CancellationToken ct)
    {
        var registro = await mediator.Send(comando, ct);
        return Created($"/api/v1/auditoria/registros/{registro.Id}", registro);
    }

    /// <summary>Consulta paginada de la bitácora con filtros opcionales por fecha, usuario y tipo de operación.</summary>
    [HttpGet("consultas")]
    [Authorize(Roles = RolesConsultaAuditoria)]
    [ProducesResponseType(typeof(BitacoraPaginadaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BitacoraPaginadaDto>> Consultar(
        [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta,
        [FromQuery] Guid? usuarioId,
        [FromQuery] string? tipoOperacion,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanio = 20,
        CancellationToken ct = default) =>
        Ok(await mediator.Send(
            new ConsultarBitacoraConsulta(desde, hasta, usuarioId, tipoOperacion, pagina, tamanio),
            ct));

    /// <summary>Verifica la integridad de toda la cadena de hashes SHA-256 de la bitácora.</summary>
    [HttpGet("verificacion")]
    [Authorize(Roles = RolesConsultaAuditoria)]
    [ProducesResponseType(typeof(ResultadoIntegridadDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ResultadoIntegridadDto>> VerificarIntegridad(CancellationToken ct) =>
        Ok(await mediator.Send(new VerificarIntegridadConsulta(), ct));

    /// <summary>Impide cualquier operación de modificación o eliminación sobre la bitácora inmutable.</summary>
    [AcceptVerbs("PUT", "PATCH", "DELETE")]
    [Route("")]
    [Route("{**ruta}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status405MethodNotAllowed)]
    public IActionResult MetodoNoPermitido() =>
        Problem(
            title: "Método no permitido",
            detail: "La bitácora de auditoría es inmutable (append-only); no se permite modificar ni eliminar registros.",
            statusCode: StatusCodes.Status405MethodNotAllowed);
}
