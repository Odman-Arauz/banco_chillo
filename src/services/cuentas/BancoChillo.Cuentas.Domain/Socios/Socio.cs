using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cuentas.Domain.Socios;

public sealed class Socio : Entidad<int>
{
    private Socio()
    {
    }

    public Cedula Cedula { get; private set; } = null!;
    public string Nombres { get; private set; } = string.Empty;
    public string Apellidos { get; private set; } = string.Empty;
    public DateOnly FechaNacimiento { get; private set; }
    public string? Email { get; private set; }
    public string? Telefono { get; private set; }
    public string? Direccion { get; private set; }
    public string Estado { get; private set; } = EstadoSocio.Activo;
    public Guid? UsuarioId { get; private set; }

    public static Socio Crear(
        string cedula,
        string nombres,
        string apellidos,
        DateOnly fechaNacimiento,
        string? email,
        string? telefono,
        string? direccion,
        Guid? usuarioId)
    {
        ValidarDatos(nombres, apellidos, fechaNacimiento);

        return new Socio
        {
            Cedula = Cedula.Crear(cedula),
            Nombres = nombres.Trim(),
            Apellidos = apellidos.Trim(),
            FechaNacimiento = fechaNacimiento,
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
            Telefono = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim(),
            Direccion = string.IsNullOrWhiteSpace(direccion) ? null : direccion.Trim(),
            Estado = EstadoSocio.Activo,
            UsuarioId = usuarioId,
        };
    }

    public void Actualizar(
        string nombres,
        string apellidos,
        DateOnly fechaNacimiento,
        string? email,
        string? telefono,
        string? direccion)
    {
        if (Estado == EstadoSocio.Inactivo)
        {
            throw new ExcepcionDominio("El socio está inactivo y no puede modificarse.");
        }

        ValidarDatos(nombres, apellidos, fechaNacimiento);
        Nombres = nombres.Trim();
        Apellidos = apellidos.Trim();
        FechaNacimiento = fechaNacimiento;
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        Telefono = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim();
        Direccion = string.IsNullOrWhiteSpace(direccion) ? null : direccion.Trim();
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
    }

    private static void ValidarDatos(string nombres, string apellidos, DateOnly fechaNacimiento)
    {
        if (string.IsNullOrWhiteSpace(nombres))
        {
            throw new ArgumentException("Los nombres son obligatorios.", nameof(nombres));
        }

        if (string.IsNullOrWhiteSpace(apellidos))
        {
            throw new ArgumentException("Los apellidos son obligatorios.", nameof(apellidos));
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
