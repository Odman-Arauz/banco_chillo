namespace BancoChillo.Cajeros.Domain.Ventanillas;

public static class TipoVentanilla
{
    public const string General = "GENERAL";
    public const string Preferencial = "PREFERENCIAL";
    public const string Empresarial = "EMPRESARIAL";

    public static bool EsValido(string? tipo) => tipo?.Trim().ToUpperInvariant() is
        General or Preferencial or Empresarial;
}