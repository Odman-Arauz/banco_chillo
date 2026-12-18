using System.Net.Http.Headers;
using BancoChillo.BuildingBlocks.Security;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace BancoChillo.BuildingBlocks.Infrastructure.Http;

/// <summary>
/// Pone en cada llamada a otro microservicio un JWT propio con rol ROLE_SERVICIO (spec-0052, RR-05).
/// - Nunca reenvía el token del usuario: el servicio llamado sabe que quien llama es un servicio, no una persona.
/// - Reutiliza el mismo token y lo renueva 1 minuto antes de que venza (Jwt:MinutosExpiracion).
/// Es singleton: un solo token por servicio. El lock evita que dos llamadas a la vez creen dos tokens.
/// </summary>
public sealed class ProveedorTokenServicio(
    IGeneradorTokenJwt generador,
    IOptions<OpcionesJwt> opcionesJwt,
    IHostEnvironment entorno,
    TimeProvider reloj)
{
    private static readonly TimeSpan MargenRenovacion = TimeSpan.FromMinutes(1);
    private readonly Lock _candado = new();
    private string? _token;
    private DateTimeOffset _renovarEn;

    public string Obtener()
    {
        lock (_candado)
        {
            var ahora = reloj.GetUtcNow();
            if (_token is null || ahora >= _renovarEn)
            {
                // Guid.Empty como "usuario": no es una persona. La identificación dice qué servicio llama.
                _token = generador.Generar(Guid.Empty, $"servicio:{entorno.ApplicationName}", [RolesBancarios.Servicio]);
                _renovarEn = ahora.AddMinutes(opcionesJwt.Value.MinutosExpiracion) - MargenRenovacion;
            }

            return _token;
        }
    }
}

/// <summary>Agrega "Authorization: Bearer &lt;token de servicio&gt;" a la petición.</summary>
public sealed class TokenServicioHandler(ProveedorTokenServicio proveedor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken ct)
    {
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", proveedor.Obtener());
        return base.SendAsync(peticion, ct);
    }
}
