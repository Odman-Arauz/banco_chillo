using BancoChillo.Auth.Application.Servicios;
using Microsoft.AspNetCore.DataProtection;

namespace BancoChillo.Auth.Infrastructure.Seguridad;

/// <summary>
/// Cifra los secretos TOTP en reposo utilizando Data Protection de ASP.NET Core.
/// </summary>
public sealed class CifradorSecretosDataProtection(IDataProtectionProvider proveedor) : ICifradorSecretos
{
    private readonly IDataProtector _protector = proveedor.CreateProtector("BancoChillo.Auth.MfaSecreto");

    public string Cifrar(string textoPlano) => _protector.Protect(textoPlano);

    public string Descifrar(string textoCifrado) => _protector.Unprotect(textoCifrado);
}
