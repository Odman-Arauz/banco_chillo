using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BancoChillo.Auth.Application.Usuarios.Comandos;
using BancoChillo.Auth.Application.Usuarios.Consultas;
using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Security;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BancoChillo.Auth.Api.Controllers;

/// <summary>
/// Autenticación, registro, segundo factor (MFA/TOTP) y gestión de sesiones JWT.
/// </summary>
[ApiController]
[Route("api/v1/auth")]
[Authorize]
public sealed class AuthController(ISender mediator) : ControllerBase
{
    /// <summary>Inicia sesión con cédula y contraseña. Devuelve tokens o un desafío MFA si aplica.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IniciarSesionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IniciarSesionDto>> IniciarSesion(IniciarSesionRequest request, CancellationToken ct)
    {
        var (ipOrigen, agente) = ObtenerMetadatosCliente();
        var resultado = await mediator.Send(
            new IniciarSesionComando(request.Identificacion, request.Clave, ipOrigen, agente),
            ct);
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

    /// <summary>Genera el secreto TOTP y la URI otpauth:// para configurar la app de autenticación.</summary>
    [HttpPost("mfa/activar")]
    [ProducesResponseType(typeof(MfaActivacionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MfaActivacionDto>> ActivarMfa(CancellationToken ct)
    {
        var resultado = await mediator.Send(new ActivarMfaComando(ObtenerUsuarioIdAutenticado()), ct);
        return Ok(resultado);
    }

    /// <summary>Confirma la activación del segundo factor validando un código de 6 dígitos.</summary>
    [HttpPost("mfa/confirmar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ConfirmarMfa(CodigoMfaRequest request, CancellationToken ct)
    {
        await mediator.Send(new ConfirmarMfaComando(ObtenerUsuarioIdAutenticado(), request.Codigo), ct);
        return NoContent();
    }

    /// <summary>Verifica el desafío MFA junto con el código TOTP y emite los tokens de sesión.</summary>
    [HttpPost("mfa/verificar")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IniciarSesionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IniciarSesionDto>> VerificarMfa(VerificarMfaRequest request, CancellationToken ct)
    {
        var (ipOrigen, agente) = ObtenerMetadatosCliente();
        var resultado = await mediator.Send(
            new VerificarMfaComando(request.TokenDesafio, request.Codigo, ipOrigen, agente),
            ct);
        return Ok(resultado);
    }

    /// <summary>Renueva el par accessToken/refreshToken aplicando rotación y detección de reúso.</summary>
    [HttpPost("renovar")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokensRenovadosDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TokensRenovadosDto>> RenovarToken(RefreshTokenRequest request, CancellationToken ct)
    {
        var (ipOrigen, agente) = ObtenerMetadatosCliente();
        var resultado = await mediator.Send(
            new RenovarTokenComando(request.RefreshToken, ipOrigen, agente),
            ct);
        return Ok(resultado);
    }

    /// <summary>Cierra la sesión actual revocando el refresh token indicado.</summary>
    [HttpPost("cerrar-sesion")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CerrarSesion(RefreshTokenRequest request, CancellationToken ct)
    {
        await mediator.Send(new CerrarSesionComando(ObtenerUsuarioIdAutenticado(), request.RefreshToken), ct);
        return NoContent();
    }

    /// <summary>Lista usuarios paginados con filtros y con identificación enmascarada.</summary>
    [HttpGet("usuarios")]
    [Authorize(Roles = RolesBancarios.Administracion)]
    [ProducesResponseType(typeof(ResultadoPaginado<UsuarioResumenDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ResultadoPaginado<UsuarioResumenDto>>> ListarUsuarios(
        [FromQuery] string? busqueda,
        [FromQuery] string? rol,
        [FromQuery] string? estado,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanio = 20,
        CancellationToken ct = default)
    {
        var resultado = await mediator.Send(new ListarUsuariosConsulta(busqueda, rol, estado, pagina, tamanio), ct);
        return Ok(resultado);
    }

    /// <summary>Obtiene el detalle de un usuario por identificador sin exponer credenciales ni secretos.</summary>
    [HttpGet("usuarios/{id:guid}")]
    [Authorize(Roles = RolesBancarios.Administracion)]
    [ProducesResponseType(typeof(UsuarioDetalleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UsuarioDetalleDto>> ObtenerUsuario(Guid id, CancellationToken ct)
    {
        var usuario = await mediator.Send(new ObtenerUsuarioConsulta(id), ct);
        return Ok(usuario);
    }

    /// <summary>Obtiene el historial paginado de intentos de acceso de un usuario.</summary>
    [HttpGet("usuarios/{id:guid}/intentos")]
    [Authorize(Roles = $"{RolesBancarios.Administracion},{RolesBancarios.Auditor}")]
    [ProducesResponseType(typeof(ResultadoPaginado<IntentoAccesoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResultadoPaginado<IntentoAccesoDto>>> ListarIntentos(
        Guid id,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanio = 20,
        CancellationToken ct = default)
    {
        var resultado = await mediator.Send(new ListarIntentosAccesoConsulta(id, pagina, tamanio), ct);
        return Ok(resultado);
    }

    /// <summary>Obtiene el perfil del usuario autenticado (claim sub).</summary>
    [HttpGet("perfil")]
    [ProducesResponseType(typeof(UsuarioDetalleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UsuarioDetalleDto>> ObtenerPerfil(CancellationToken ct)
    {
        var perfil = await mediator.Send(new ObtenerMiPerfilConsulta(ObtenerUsuarioIdAutenticado()), ct);
        return Ok(perfil);
    }

    /// <summary>Lista el catálogo de roles disponibles en Auth.</summary>
    [HttpGet("roles")]
    [Authorize(Roles = RolesBancarios.Administracion)]
    [ProducesResponseType(typeof(IReadOnlyList<RolDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<RolDto>>> ListarRoles(CancellationToken ct)
    {
        var roles = await mediator.Send(new ListarRolesConsulta(), ct);
        return Ok(roles);
    }

    private (string? IpOrigen, string? Agente) ObtenerMetadatosCliente() =>
        (HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString());

    private Guid ObtenerUsuarioIdAutenticado()
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(sub, out var id)
            ? id
            : throw new ExcepcionNoAutorizado("Token de usuario inválido.");
    }
}

public sealed record IniciarSesionRequest(string Identificacion, string Clave);

public sealed record CodigoMfaRequest(string Codigo);

public sealed record VerificarMfaRequest(string TokenDesafio, string Codigo);

public sealed record RefreshTokenRequest(string RefreshToken);
