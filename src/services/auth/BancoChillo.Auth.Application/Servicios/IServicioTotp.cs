namespace BancoChillo.Auth.Application.Servicios;

/// <summary>
/// Servicio de generación y verificación de códigos TOTP (RFC 6238) para Google/Microsoft Authenticator.
/// </summary>
public interface IServicioTotp
{
    string GenerarSecretoBase32();

    string ConstruirUriOtpauth(string identificacion, string secretoBase32);

    bool VerificarCodigo(string secretoBase32, string codigo, DateTimeOffset ahora, out long pasoUsado);
}
