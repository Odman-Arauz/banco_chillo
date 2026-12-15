using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Auditoria.Domain.Registros;

/// <summary>
/// Registro inmutable de la bitácora de auditoría. Tabla: auditoria_bc.bitacora_operaciones.
/// Solo expone creación (<see cref="Crear"/>); no existen métodos de modificación ni eliminación.
/// </summary>
public sealed class RegistroAuditoria : Entidad<long>
{
    public Guid EventoId { get; private set; }
    public string TipoOperacion { get; private set; } = string.Empty;
    public Guid UsuarioId { get; private set; }
    public string ServicioOrigen { get; private set; } = string.Empty;
    public string? DatosAntes { get; private set; }
    public string? DatosDespues { get; private set; }
    public string? IpOrigen { get; private set; }
    public DateTime FechaTimestamp { get; private set; }
    public string? HashAnterior { get; private set; }
    public string HashIntegridad { get; private set; } = string.Empty;

    // Constructor privado requerido por Entity Framework Core.
    private RegistroAuditoria()
    {
    }

    public static RegistroAuditoria Crear(
        Guid eventoId,
        string tipoOperacion,
        Guid usuarioId,
        string servicioOrigen,
        string? datosAntes,
        string? datosDespues,
        string? ipOrigen,
        DateTime? fechaTimestamp,
        string? hashAnterior)
    {
        if (eventoId == Guid.Empty)
        {
            throw new ExcepcionDominio("El identificador del evento es obligatorio.");
        }

        if (!Registros.TipoOperacion.EsValido(tipoOperacion))
        {
            throw new ExcepcionDominio($"El tipo de operación '{tipoOperacion}' no es válido.");
        }

        if (usuarioId == Guid.Empty)
        {
            throw new ExcepcionDominio("El identificador del usuario es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(servicioOrigen))
        {
            throw new ExcepcionDominio("El servicio de origen es obligatorio.");
        }

        var tipoNormalizado = Registros.TipoOperacion.Normalizar(tipoOperacion);
        var servicioNormalizado = servicioOrigen.Trim();
        var ipNormalizada = string.IsNullOrWhiteSpace(ipOrigen) ? null : ipOrigen.Trim();
        var datosAntesCanonico = CalculadorHashIntegridad.NormalizarJson(datosAntes);
        var datosDespuesCanonico = CalculadorHashIntegridad.NormalizarJson(datosDespues);
        var fechaUtc = CalculadorHashIntegridad.TruncarAMicrosegundosUtc(fechaTimestamp ?? DateTime.UtcNow);
        var previo = string.IsNullOrWhiteSpace(hashAnterior)
            ? CalculadorHashIntegridad.HashGenesis
            : hashAnterior.Trim().ToLowerInvariant();

        var hashIntegridad = CalculadorHashIntegridad.Calcular(
            previo,
            eventoId,
            tipoNormalizado,
            usuarioId,
            servicioNormalizado,
            datosAntesCanonico,
            datosDespuesCanonico,
            ipNormalizada,
            fechaUtc);

        return new RegistroAuditoria
        {
            EventoId = eventoId,
            TipoOperacion = tipoNormalizado,
            UsuarioId = usuarioId,
            ServicioOrigen = servicioNormalizado,
            DatosAntes = datosAntesCanonico,
            DatosDespues = datosDespuesCanonico,
            IpOrigen = ipNormalizada,
            FechaTimestamp = fechaUtc,
            HashAnterior = previo,
            HashIntegridad = hashIntegridad,
        };
    }
}
