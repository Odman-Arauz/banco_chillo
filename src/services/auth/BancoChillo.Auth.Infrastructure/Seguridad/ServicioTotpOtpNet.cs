using BancoChillo.Auth.Application.Servicios;
using OtpNet;

namespace BancoChillo.Auth.Infrastructure.Seguridad;

/// <summary>
/// Implementación RFC 6238 (TOTP) usando Otp.NET con tolerancia de ±1 intervalo de 30 segundos.
/// </summary>
public sealed class ServicioTotpOtpNet : IServicioTotp
{
    private const string Emisor = "Banco Chillo";

    public string GenerarSecretoBase32()
    {
        var bytes = KeyGeneration.GenerateRandomKey(20);
        return Base32Encoding.ToString(bytes);
    }

    public string ConstruirUriOtpauth(string identificacion, string secretoBase32)
    {
        var etiqueta = Uri.EscapeDataString($"{Emisor}:{identificacion}");
        var emisor = Uri.EscapeDataString(Emisor);
        return $"otpauth://totp/{etiqueta}?secret={secretoBase32}&issuer={emisor}&digits=6&period=30";
    }

    public bool VerificarCodigo(string secretoBase32, string codigo, DateTimeOffset ahora, out long pasoUsado)
    {
        var secreto = Base32Encoding.ToBytes(secretoBase32);
        var totp = new Totp(secreto, step: 30, totpSize: 6);
        return totp.VerifyTotp(ahora.UtcDateTime, codigo, out pasoUsado, new VerificationWindow(previous: 1, future: 1));
    }
}
