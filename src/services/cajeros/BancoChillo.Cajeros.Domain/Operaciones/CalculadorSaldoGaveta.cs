using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cajeros.Domain.Operaciones;

/// <summary>
/// Calcula el saldo teórico de efectivo en gaveta y valida la precisión monetaria en USD.
/// </summary>
public static class CalculadorSaldoGaveta
{
    public static void ValidarMonto(decimal monto)
    {
        if (monto <= 0)
        {
            throw new ExcepcionDominio("El monto de la operación debe ser mayor a cero.");
        }

        if (decimal.Round(monto, 2) != monto)
        {
            throw new ExcepcionDominio("El monto no puede tener más de dos decimales.");
        }
    }

    public static decimal Calcular(decimal saldoInicial, IEnumerable<OperacionVentanilla> operaciones)
    {
        decimal depositos = 0m;
        decimal retiros = 0m;

        foreach (var operacion in operaciones)
        {
            if (operacion.Tipo == TipoOperacionVentanilla.Deposito)
            {
                depositos += operacion.Monto;
            }
            else if (operacion.Tipo == TipoOperacionVentanilla.Retiro)
            {
                retiros += operacion.Monto;
            }
        }

        return Calcular(saldoInicial, depositos, retiros);
    }

    public static decimal Calcular(decimal saldoInicial, decimal totalDepositos, decimal totalRetiros) =>
        saldoInicial + totalDepositos - totalRetiros;
}
