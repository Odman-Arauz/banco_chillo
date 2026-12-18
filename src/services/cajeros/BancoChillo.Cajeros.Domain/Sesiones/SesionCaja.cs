using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cajeros.Domain.Denominaciones;
using BancoChillo.Cajeros.Domain.Ventanillas;

namespace BancoChillo.Cajeros.Domain.Sesiones;

public sealed class SesionCaja : Entidad<Guid>
{
    public int VentanillaId { get; private set; }
    public Guid CajeroId { get; private set; }
    public DateTimeOffset FechaApertura { get; private set; }
    public decimal SaldoInicial { get; private set; }
    public string Estado { get; private set; } = "ABIERTA";

    private SesionCaja()
    {
    }

    public static SesionCaja Abrir(
        Ventanilla ventanilla,
        Guid cajeroId,
        IReadOnlyCollection<(Denominacion Denominacion, int Cantidad)> desglose,
        DateTimeOffset ahora)
    {
        if (cajeroId == Guid.Empty)
        {
            throw new ExcepcionDominio("El cajero autenticado es obligatorio para abrir la caja.");
        }

        if (ventanilla.Estado != EstadoVentanilla.Disponible)
        {
            throw new ExcepcionDominio("Solo se puede abrir caja en una ventanilla DISPONIBLE.");
        }

        if (desglose.Count == 0)
        {
            throw new ExcepcionDominio("El desglose del fondo inicial es obligatorio.");
        }

        if (desglose.Any(linea => !linea.Denominacion.Activa || linea.Cantidad is < 0 or > 10_000))
        {
            throw new ExcepcionDominio("El desglose contiene denominaciones inactivas o cantidades no válidas.");
        }

        if (desglose.Select(linea => linea.Denominacion.Id).Distinct().Count() != desglose.Count)
        {
            throw new ExcepcionDominio("El desglose no puede repetir denominaciones.");
        }

        var saldoInicial = desglose.Sum(linea => linea.Denominacion.Valor * linea.Cantidad);
        if (saldoInicial <= 0)
        {
            throw new ExcepcionDominio("El fondo inicial debe ser mayor que cero.");
        }

        return new SesionCaja
        {
            Id = Guid.NewGuid(),
            VentanillaId = ventanilla.Id,
            CajeroId = cajeroId,
            FechaApertura = ahora,
            SaldoInicial = saldoInicial,
            Estado = "ABIERTA",
        };
    }
}
