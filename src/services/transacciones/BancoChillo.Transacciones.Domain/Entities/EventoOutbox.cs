namespace BancoChillo.Transacciones.Domain.Entities;

public sealed class EventoOutbox
{
    private EventoOutbox()
    {
        Tipo = string.Empty;
        ServicioOrigen = string.Empty;
        Datos = string.Empty;
    }

    public Guid EventoId { get; private set; }
    public string Tipo { get; private set; }
    public DateTimeOffset OcurridoEn { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string ServicioOrigen { get; private set; }
    public string? IpOrigen { get; private set; }
    public Guid CorrelacionId { get; private set; }
    public string Datos { get; private set; }

    public static EventoOutbox Crear(
        string tipo,
        DateTimeOffset ocurridoEn,
        Guid usuarioId,
        string servicioOrigen,
        string? ipOrigen,
        Guid correlacionId,
        string datos) =>
        new()
        {
            EventoId = Guid.NewGuid(),
            Tipo = tipo,
            OcurridoEn = ocurridoEn,
            UsuarioId = usuarioId,
            ServicioOrigen = servicioOrigen,
            IpOrigen = ipOrigen,
            CorrelacionId = correlacionId,
            Datos = datos,
        };
}
