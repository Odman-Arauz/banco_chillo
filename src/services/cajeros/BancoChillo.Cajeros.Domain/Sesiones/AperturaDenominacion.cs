using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cajeros.Domain.Denominaciones;

namespace BancoChillo.Cajeros.Domain.Sesiones;

public sealed class AperturaDenominacion : Entidad<long>
{
    public Guid SesionCajaId { get; private set; }
    public int DenominacionId { get; private set; }
    public decimal ValorUnitario { get; private set; }
    public int Cantidad { get; private set; }
    public decimal Subtotal { get; private set; }

    private AperturaDenominacion()
    {
    }

    public static AperturaDenominacion Crear(Guid sesionCajaId, Denominacion denominacion, int cantidad)
    {
        if (sesionCajaId == Guid.Empty || !denominacion.Activa || cantidad is < 0 or > 10_000)
        {
            throw new ExcepcionDominio("Los datos de la línea de apertura no son válidos.");
        }

        return new AperturaDenominacion
        {
            SesionCajaId = sesionCajaId,
            DenominacionId = denominacion.Id,
            ValorUnitario = denominacion.Valor,
            Cantidad = cantidad,
            Subtotal = denominacion.Valor * cantidad,
        };
    }
}
