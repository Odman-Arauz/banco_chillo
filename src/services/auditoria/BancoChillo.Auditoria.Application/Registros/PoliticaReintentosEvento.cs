namespace BancoChillo.Auditoria.Application.Registros;

public sealed class PoliticaReintentosEvento
{
    public const int MaximoIntentos = 5;

    public bool DebeEnviarAFallidos(int intento) => intento >= MaximoIntentos;
}
