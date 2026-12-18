using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cuentas.Domain.Socios;

public sealed class Socio : Entidad<Guid>
{
    private Socio()
    {
    }

    public string Identificacion { get; private set; } = string.Empty;
    public string Nombres { get; private set; } = string.Empty;
    public string Apellidos { get; private set; } = string.Empty;
    public DateOnly FechaNacimiento { get; private set; }
    public string Correo { get; private set; } = string.Empty;
    public string? Telefono { get; private set; }
    public string Estado { get; private set; } = EstadoSocio.Activo;
    public Guid? UsuarioId { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ActualizadoEn { get; private set; } = DateTimeOffset.UtcNow;

    public static Socio Crear(
        string identificacion,
        string nombres,
        string apellidos,
        DateOnly fechaNacimiento,
        string correo,
        string? telefono,
        Guid? usuarioId)
    {
        ValidarDatos(nombres, apellidos, fechaNacimiento);

        return new Socio
        {
            Id = Guid.NewGuid(),
            Identificacion = Cedula.Validar(identificacion),
            Nombres = nombres.Trim(),
            Apellidos = apellidos.Trim(),
            FechaNacimiento = fechaNacimiento,
            Correo = correo.Trim(),
            Telefono = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim(),
            Estado = EstadoSocio.Activo,
            UsuarioId = usuarioId,
        };
    }

    public void Actualizar(
        string nombres,
        string apellidos,
        DateOnly fechaNacimiento,
        string correo,
        string? telefono)
    {
        if (Estado == EstadoSocio.Inactivo)
        {
            throw new ExcepcionDominio("El socio está inactivo y no puede modificarse.");
        }

        ValidarDatos(nombres, apellidos, fechaNacimiento);
        Nombres = nombres.Trim();
        Apellidos = apellidos.Trim();
        FechaNacimiento = fechaNacimiento;
        Correo = correo.Trim();
        Telefono = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim();
        ActualizadoEn = DateTimeOffset.UtcNow;
    }

    public void Desactivar(bool tieneCuentasActivas)
    {
        if (Estado == EstadoSocio.Inactivo)
        {
            throw new ExcepcionDominio("El socio ya está inactivo.");
        }

        if (tieneCuentasActivas)
        {
            throw new ExcepcionDominio("No se puede desactivar un socio con cuentas activas.");
        }

        Estado = EstadoSocio.Inactivo;
        ActualizadoEn = DateTimeOffset.UtcNow;
    }

    public void VincularUsuario(Guid usuarioId)
    {
        if (usuarioId == Guid.Empty)
        {
            throw new ExcepcionDominio("El usuario es obligatorio.");
        }

        UsuarioId = usuarioId;
        ActualizadoEn = DateTimeOffset.UtcNow;
    }

    private static void ValidarDatos(string nombres, string apellidos, DateOnly fechaNacimiento)
    {
        if (string.IsNullOrWhiteSpace(nombres))
        {
            throw new ExcepcionDominio("Los nombres son obligatorios.");
        }

        if (string.IsNullOrWhiteSpace(apellidos))
        {
            throw new ExcepcionDominio("Los apellidos son obligatorios.");
        }

        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var edad = hoy.Year - fechaNacimiento.Year;
        if (fechaNacimiento > hoy.AddYears(-edad))
        {
            edad--;
        }

        if (edad < 18)
        {
            throw new ExcepcionDominio("El socio debe ser mayor de 18 años.");
        }
    }
}
