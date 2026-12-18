using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cajeros.Domain.Ventanillas;

public sealed class Ventanilla : Entidad<int>
{
    public int AgenciaId { get; private set; }
    public int NumeroVentanilla { get; private set; }
    public string Tipo { get; private set; } = TipoVentanilla.General;
    public string Estado { get; private set; } = EstadoVentanilla.Disponible;

    private Ventanilla()
    {
    }

    public static Ventanilla Crear(int agenciaId, int numeroVentanilla, string tipo)
    {
        if (agenciaId <= 0)
        {
            throw new ExcepcionDominio("La agencia es obligatoria para crear una ventanilla.");
        }

        if (numeroVentanilla is < 1 or > 50)
        {
            throw new ExcepcionDominio("El número de ventanilla debe estar entre 1 y 50.");
        }

        if (!TipoVentanilla.EsValido(tipo))
        {
            throw new ExcepcionDominio("El tipo de ventanilla no es válido.");
        }

        return new Ventanilla
        {
            AgenciaId = agenciaId,
            NumeroVentanilla = numeroVentanilla,
            Tipo = tipo.Trim().ToUpperInvariant(),
            Estado = EstadoVentanilla.Disponible,
        };
    }

    public void ActualizarTipo(string tipo)
    {
        if (Estado == EstadoVentanilla.Inactiva)
        {
            throw new ExcepcionDominio("Una ventanilla inactiva no puede modificarse.");
        }

        if (!TipoVentanilla.EsValido(tipo))
        {
            throw new ExcepcionDominio("El tipo de ventanilla no es válido.");
        }

        Tipo = tipo.Trim().ToUpperInvariant();
    }

    public void Desactivar(bool tieneCajaAbierta)
    {
        if (tieneCajaAbierta || Estado == EstadoVentanilla.Ocupada)
        {
            throw new ExcepcionDominio("No se puede desactivar una ventanilla ocupada con una caja abierta.");
        }

        if (Estado == EstadoVentanilla.Inactiva)
        {
            throw new ExcepcionDominio("La ventanilla ya está inactiva.");
        }

        Estado = EstadoVentanilla.Inactiva;
    }

    public void Ocupar()
    {
        if (Estado != EstadoVentanilla.Disponible)
        {
            throw new ExcepcionDominio("Solo se puede abrir caja en una ventanilla DISPONIBLE.");
        }

        Estado = EstadoVentanilla.Ocupada;
    }

    public void Liberar()
    {
        if (Estado != EstadoVentanilla.Ocupada)
        {
            throw new ExcepcionDominio("Solo se puede liberar una ventanilla OCUPADA.");
        }

        Estado = EstadoVentanilla.Disponible;
    }
}