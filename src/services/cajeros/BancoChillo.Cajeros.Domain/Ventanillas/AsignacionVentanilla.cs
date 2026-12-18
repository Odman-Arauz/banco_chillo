using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cajeros.Domain.Ventanillas;

public sealed class AsignacionVentanilla : Entidad<Guid>
{
    public int VentanillaId { get; private set; }
    public Guid CajeroId { get; private set; }
    public DateTimeOffset VigenteDesde { get; private set; }
    public DateTimeOffset? VigenteHasta { get; private set; }
    public Guid AsignadoPor { get; private set; }

    private AsignacionVentanilla()
    {
    }

    public static AsignacionVentanilla Asignar(int ventanillaId, Guid cajeroId, Guid asignadoPor, DateTimeOffset ahora)
    {
        if (ventanillaId <= 0 || cajeroId == Guid.Empty || asignadoPor == Guid.Empty)
        {
            throw new ExcepcionDominio("La ventanilla, el cajero y el usuario asignador son obligatorios.");
        }

        return new AsignacionVentanilla
        {
            Id = Guid.NewGuid(),
            VentanillaId = ventanillaId,
            CajeroId = cajeroId,
            AsignadoPor = asignadoPor,
            VigenteDesde = ahora,
        };
    }

    public void Finalizar(DateTimeOffset ahora)
    {
        if (VigenteHasta.HasValue)
        {
            throw new ExcepcionDominio("La asignación de ventanilla ya fue finalizada.");
        }

        if (ahora < VigenteDesde)
        {
            throw new ExcepcionDominio("La fecha de finalización no puede preceder a la asignación.");
        }

        VigenteHasta = ahora;
    }
}
