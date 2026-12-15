using BancoChillo.Auth.Application.Usuarios.Comandos;
using BancoChillo.BuildingBlocks.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BancoChillo.Auth.Api.Controllers;

/// <summary>
/// Autenticación y registro de usuarios bancarios con emisión de JWT.
/// </summary>
[ApiController]
[Route("api/v1/auth")]
[Authorize]
public sealed class AuthController(ISender mediator) : ControllerBase
{
    /// <summary>Inicia sesión con cédula y contraseña, devolviendo un token JWT y roles.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IniciarSesionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IniciarSesionDto>> IniciarSesion(IniciarSesionRequest request, CancellationToken ct)
    {
        var ipOrigen = HttpContext.Connection.RemoteIpAddress?.ToString();
        var resultado = await mediator.Send(new IniciarSesionComando(request.Identificacion, request.Clave, ipOrigen), ct);
        return Ok(resultado);
    }

    /// <summary>Registra un nuevo usuario bancario con un rol asignado. Requiere rol administrativo.</summary>
    [HttpPost("registro")]
    [Authorize(Roles = RolesBancarios.Administracion)]
    [ProducesResponseType(typeof(UsuarioRegistradoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<UsuarioRegistradoDto>> Registrar(RegistrarUsuarioComando comando, CancellationToken ct)
    {
        var usuario = await mediator.Send(comando, ct);
        return StatusCode(StatusCodes.Status201Created, usuario);
    }
}

public sealed record IniciarSesionRequest(string Identificacion, string Clave);
