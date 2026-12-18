using BancoChillo.Cajeros.Domain.Denominaciones;
using BancoChillo.Cajeros.Domain.Sesiones;
using BancoChillo.Cajeros.Domain.Ventanillas;

namespace BancoChillo.Cajeros.Application.Sesiones;

public sealed record DenominacionDto(int Id, string Tipo, decimal Valor)
{
    public static DenominacionDto DesdeEntidad(Denominacion denominacion) =>
        new(denominacion.Id, denominacion.Tipo, denominacion.Valor);
}

public sealed record AsignacionVentanillaDto(
    Guid Id,
    int VentanillaId,
    Guid CajeroId,
    Guid AsignadoPor,
    DateTimeOffset VigenteDesde,
    DateTimeOffset? VigenteHasta)
{
    public static AsignacionVentanillaDto DesdeEntidad(AsignacionVentanilla asignacion) =>
        new(asignacion.Id, asignacion.VentanillaId, asignacion.CajeroId,
            asignacion.AsignadoPor, asignacion.VigenteDesde, asignacion.VigenteHasta);
}

public sealed record AperturaDenominacionDto(
    long Id,
    int DenominacionId,
    decimal ValorUnitario,
    int Cantidad,
    decimal Subtotal)
{
    public static AperturaDenominacionDto DesdeEntidad(AperturaDenominacion linea) =>
        new(linea.Id, linea.DenominacionId, linea.ValorUnitario, linea.Cantidad, linea.Subtotal);
}

public sealed record SesionCajaDto(
    Guid Id,
    int VentanillaId,
    Guid CajeroId,
    DateTimeOffset FechaApertura,
    decimal SaldoInicial,
    string Estado,
    IReadOnlyList<AperturaDenominacionDto> Desglose)
{
    public static SesionCajaDto DesdeEntidad(SesionCaja sesion, IReadOnlyList<AperturaDenominacion> desglose) =>
        new(sesion.Id, sesion.VentanillaId, sesion.CajeroId, sesion.FechaApertura,
            sesion.SaldoInicial, sesion.Estado, desglose.Select(AperturaDenominacionDto.DesdeEntidad).ToList());
}

public sealed record LineaDesgloseRequest(int DenominacionId, int Cantidad);
