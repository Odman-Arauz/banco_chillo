using BancoChillo.Cajeros.Domain.Ventanillas;

namespace BancoChillo.Cajeros.Application.Ventanillas;

public sealed record VentanillaDto(int Id, int AgenciaId, int NumeroVentanilla, string Tipo, string Estado)
{
    public static VentanillaDto DesdeEntidad(Ventanilla ventanilla) =>
        new(ventanilla.Id, ventanilla.AgenciaId, ventanilla.NumeroVentanilla, ventanilla.Tipo, ventanilla.Estado);
}