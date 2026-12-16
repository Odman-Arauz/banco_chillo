using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BancoChillo.Auth.Application.Servicios;
using BancoChillo.BuildingBlocks.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BancoChillo.Auth.Infrastructure.Seguridad;

/// <summary>
/// Genera tokens de desafío MFA con audiencia separada ("BancoChillo.Mfa") y refresh tokens opacos con hash SHA-256.
/// </summary>
public sealed class GeneradorTokensSesionJwt(
    IOptions<OpcionesJwt> opciones,
    TimeProvider? reloj = null) : IGeneradorTokensSesion
{
    public const string AudienciaMfa = "BancoChillo.Mfa";
    private const string PropositoMfa = "mfa";

    private readonly OpcionesJwt _opciones = opciones.Value;
    private readonly TimeProvider _reloj = reloj ?? TimeProvider.System;

    public string GenerarTokenDesafioMfa(Guid usuarioId, string identificacion, DateTimeOffset ahora, out DateTimeOffset expiraEn)
    {
        expiraEn = ahora.AddMinutes(5);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuarioId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("identificacion", identificacion),
            new("proposito", PropositoMfa),
        };

        var credenciales = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opciones.Secreto)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _opciones.Emisor,
            audience: AudienciaMfa,
            claims: claims,
            notBefore: ahora.UtcDateTime,
            expires: expiraEn.UtcDateTime,
            signingCredentials: credenciales);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public Guid? ValidarTokenDesafioMfa(string tokenDesafio)
    {
        if (string.IsNullOrWhiteSpace(tokenDesafio))
        {
            return null;
        }

        var manejador = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var parametros = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _opciones.Emisor,
            ValidateAudience = true,
            ValidAudience = AudienciaMfa,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opciones.Secreto)),
            ValidateLifetime = true,
            LifetimeValidator = (notBefore, expires, _, _) =>
            {
                var ahora = _reloj.GetUtcNow().UtcDateTime;
                var tolerancia = TimeSpan.FromSeconds(30);
                if (notBefore.HasValue && ahora + tolerancia < notBefore.Value)
                {
                    return false;
                }

                return expires.HasValue && ahora - tolerancia <= expires.Value;
            },
        };

        try
        {
            var principal = manejador.ValidateToken(tokenDesafio, parametros, out _);
            var proposito = principal.FindFirst("proposito")?.Value;
            if (proposito != PropositoMfa)
            {
                return null;
            }

            var sub = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            return Guid.TryParse(sub, out var usuarioId) ? usuarioId : null;
        }
        catch (SecurityTokenException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    public (string TokenPlano, string TokenHash) GenerarRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        var tokenPlano = Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        return (tokenPlano, CalcularHashRefreshToken(tokenPlano));
    }

    public string CalcularHashRefreshToken(string tokenPlano)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(tokenPlano));
        return Convert.ToHexStringLower(hash);
    }
}
