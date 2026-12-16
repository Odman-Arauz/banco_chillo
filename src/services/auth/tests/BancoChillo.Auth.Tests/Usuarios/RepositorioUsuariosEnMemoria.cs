using BancoChillo.Auth.Application.Servicios;
using BancoChillo.Auth.Domain.Usuarios;
using BancoChillo.BuildingBlocks.Security;

namespace BancoChillo.Auth.Tests.Usuarios;

/// <summary>
/// Repositorio en memoria para pruebas unitarias de Auth sin dependencia de PostgreSQL/Docker.
/// </summary>
internal sealed class RepositorioUsuariosEnMemoria : IUsuarioRepositorio
{
    private readonly List<Usuario> _usuarios = [];
    private readonly List<Rol> _roles =
    [
        Rol.Crear(1, RolesBancarios.SuperAdmin, "Super Administrador"),
        Rol.Crear(2, RolesBancarios.Admin, "Administrador de Agencia"),
        Rol.Crear(3, RolesBancarios.SupervisorCaja, "Supervisor de Ventanilla"),
        Rol.Crear(4, RolesBancarios.Cajero, "Cajero de Ventanilla"),
        Rol.Crear(5, RolesBancarios.OficialCredito, "Oficial de Crédito"),
        Rol.Crear(6, RolesBancarios.Socio, "Socio / Cliente"),
        Rol.Crear(7, "ROLE_AUDITOR", "Auditor de Cumplimiento"),
    ];

    public List<IntentoAcceso> IntentosRegistrados { get; } = [];
    public List<RefreshToken> RefreshTokens { get; } = [];
    public int VecesGuardado { get; private set; }

    public Task<Usuario?> ObtenerPorIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(_usuarios.FirstOrDefault(u => u.Id == id));

    public Task<Usuario?> ObtenerPorIdentificacionAsync(string identificacion, CancellationToken ct) =>
        Task.FromResult(_usuarios.FirstOrDefault(u => u.Identificacion.Valor == identificacion.Trim()));

    public Task<Rol?> ObtenerRolPorCodigoAsync(string codigoRol, CancellationToken ct) =>
        Task.FromResult(_roles.FirstOrDefault(r => r.Codigo == codigoRol.Trim().ToUpperInvariant()));

    public Task<bool> ExisteCorreoAsync(string correo, CancellationToken ct) =>
        Task.FromResult(_usuarios.Any(u => u.Correo == correo.Trim().ToLowerInvariant()));

    public Task<bool> ExisteIdentificacionAsync(string identificacion, CancellationToken ct) =>
        Task.FromResult(_usuarios.Any(u => u.Identificacion.Valor == identificacion.Trim()));

    public void Agregar(Usuario usuario) => _usuarios.Add(usuario);

    public Task RegistrarIntentoAsync(IntentoAcceso intento, CancellationToken ct)
    {
        IntentosRegistrados.Add(intento);
        return Task.CompletedTask;
    }

    public Task AgregarRefreshTokenAsync(RefreshToken refreshToken, CancellationToken ct)
    {
        RefreshTokens.Add(refreshToken);
        return Task.CompletedTask;
    }

    public Task<RefreshToken?> ObtenerRefreshTokenPorHashAsync(string tokenHash, CancellationToken ct) =>
        Task.FromResult(RefreshTokens.FirstOrDefault(t => t.TokenHash == tokenHash));

    public Task RevocarTodosRefreshTokensAsync(Guid usuarioId, DateTimeOffset ahora, CancellationToken ct)
    {
        foreach (var token in RefreshTokens.Where(t => t.UsuarioId == usuarioId && !t.RevocadoEn.HasValue))
        {
            token.Revocar(ahora);
        }

        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct)
    {
        VecesGuardado++;
        return Task.CompletedTask;
    }

    public Usuario SembrarUsuario(
        string identificacion = "3000000046",
        string correo = "cajero@bancochillo.test",
        string codigoRol = RolesBancarios.Cajero,
        string claveHash = "HASH:Demo#2026")
    {
        var usuario = Usuario.Crear(
            Identificacion.Crear(identificacion),
            "Cajero Demo",
            "Uno",
            correo,
            "0990000004",
            claveHash,
            DateTimeOffset.UtcNow);
        var rol = _roles.First(r => r.Codigo == codigoRol);
        usuario.AsignarRol(rol);
        _usuarios.Add(usuario);
        return usuario;
    }
}

internal sealed class HashContrasenaFalso : IHashContrasena
{
    public string Hash(string contrasena) => $"HASH:{contrasena}";

    public bool Verificar(string contrasena, string hash) => hash == $"HASH:{contrasena}";
}

internal sealed class CifradorSecretosFalso : ICifradorSecretos
{
    public string Cifrar(string textoPlano) => $"CIFRADO:{textoPlano}";

    public string Descifrar(string textoCifrado) =>
        textoCifrado.StartsWith("CIFRADO:", StringComparison.Ordinal)
            ? textoCifrado["CIFRADO:".Length..]
            : textoCifrado;
}

internal sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
{
    private DateTimeOffset _ahora = ahora;

    public void Avanzar(TimeSpan tiempo) => _ahora = _ahora.Add(tiempo);

    public override DateTimeOffset GetUtcNow() => _ahora;
}
