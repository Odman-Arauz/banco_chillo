using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Auth.Domain.Usuarios;

/// <summary>
/// Usuario bancario (socio o funcionario). Tabla: auth_bc.usuarios.
/// </summary>
public sealed class Usuario : Entidad<Guid>
{
    public const int MaxIntentosFallidos = 3;
    public static readonly TimeSpan DuracionBloqueo = TimeSpan.FromMinutes(15);

    private readonly List<Rol> _roles = [];

    public Identificacion Identificacion { get; private set; } = default!;
    public string Nombres { get; private set; } = string.Empty;
    public string Apellidos { get; private set; } = string.Empty;
    public string Correo { get; private set; } = string.Empty;
    public string? Telefono { get; private set; }
    public string PasswordHash { get; private set; } = string.Empty;
    public bool MfaHabilitado { get; private set; }
    public string? MfaSecreto { get; private set; }
    public long? MfaUltimoPaso { get; private set; }
    public string Estado { get; private set; } = EstadoUsuario.Activo;
    public int IntentosFallidos { get; private set; }
    public DateTimeOffset? BloqueadoHasta { get; private set; }
    public DateTimeOffset? UltimoAcceso { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }
    public DateTimeOffset ActualizadoEn { get; private set; }

    public IReadOnlyCollection<Rol> Roles => _roles.AsReadOnly();

    private Usuario()
    {
    }

    public static Usuario Crear(
        Identificacion identificacion,
        string nombres,
        string apellidos,
        string correo,
        string? telefono,
        string passwordHash,
        DateTimeOffset ahora)
    {
        return new Usuario
        {
            Id = Guid.NewGuid(),
            Identificacion = identificacion,
            Nombres = nombres.Trim(),
            Apellidos = apellidos.Trim(),
            Correo = correo.Trim().ToLowerInvariant(),
            Telefono = telefono?.Trim(),
            PasswordHash = passwordHash,
            MfaHabilitado = false,
            Estado = EstadoUsuario.Activo,
            IntentosFallidos = 0,
            CreadoEn = ahora,
            ActualizadoEn = ahora,
        };
    }

    public void AsignarRol(Rol rol)
    {
        if (_roles.All(r => r.Id != rol.Id && r.Codigo != rol.Codigo))
        {
            _roles.Add(rol);
        }
    }

    public bool PuedeIniciarSesion(DateTimeOffset ahora)
    {
        if (Estado == EstadoUsuario.Inactivo)
        {
            return false;
        }

        if (Estado == EstadoUsuario.Bloqueado)
        {
            // Solo puede reintentar si el bloqueo temporal de 15 minutos ya expiró.
            return BloqueadoHasta.HasValue && BloqueadoHasta.Value <= ahora;
        }

        return Estado == EstadoUsuario.Activo;
    }

    public void RegistrarIntentoFallido(DateTimeOffset ahora)
    {
        // Si tenía un bloqueo temporal que ya venció, inicia un nuevo ciclo de intentos.
        if (Estado == EstadoUsuario.Bloqueado && BloqueadoHasta.HasValue && BloqueadoHasta.Value <= ahora)
        {
            Estado = EstadoUsuario.Activo;
            IntentosFallidos = 0;
            BloqueadoHasta = null;
        }

        IntentosFallidos++;
        if (IntentosFallidos >= MaxIntentosFallidos)
        {
            Estado = EstadoUsuario.Bloqueado;
            BloqueadoHasta = ahora.Add(DuracionBloqueo);
        }

        ActualizadoEn = ahora;
    }

    public void RegistrarAccesoExitoso(DateTimeOffset ahora)
    {
        IntentosFallidos = 0;
        BloqueadoHasta = null;
        if (Estado == EstadoUsuario.Bloqueado)
        {
            Estado = EstadoUsuario.Activo;
        }

        UltimoAcceso = ahora;
        ActualizadoEn = ahora;
    }

    public void PrepararMfa(string secretoCifrado, DateTimeOffset? ahora = null)
    {
        if (string.IsNullOrWhiteSpace(secretoCifrado))
        {
            throw new ExcepcionDominio("El secreto MFA no puede estar vacío.");
        }

        MfaSecreto = secretoCifrado;
        MfaHabilitado = false;
        MfaUltimoPaso = null;
        ActualizadoEn = ahora ?? DateTimeOffset.UtcNow;
    }

    public void ConfirmarMfa(DateTimeOffset? ahora = null)
    {
        if (string.IsNullOrWhiteSpace(MfaSecreto))
        {
            throw new ExcepcionDominio("Debe iniciar la activación de MFA antes de confirmarlo.");
        }

        MfaHabilitado = true;
        ActualizadoEn = ahora ?? DateTimeOffset.UtcNow;
    }

    public void RegistrarPasoMfa(long paso)
    {
        if (MfaUltimoPaso.HasValue && paso <= MfaUltimoPaso.Value)
        {
            throw new ExcepcionDominio("El código MFA ya fue utilizado. Espere al siguiente intervalo.");
        }

        MfaUltimoPaso = paso;
    }
}
