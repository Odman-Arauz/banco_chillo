using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.BuildingBlocks.Infrastructure.Http;

/// <summary>
/// Copia el X-Correlacion-Id de la petición en curso a la llamada hacia otro microservicio (spec-0052, RC-02).
/// Así Cajeros → Cuentas usan el mismo id y la operación se puede seguir en los logs de ambos.
/// </summary>
public sealed class PropagadorCorrelacionHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken ct)
    {
        if (Correlacion.Actual is { } id)
        {
            peticion.Headers.Remove(Correlacion.Cabecera);
            peticion.Headers.Add(Correlacion.Cabecera, id);
        }

        return base.SendAsync(peticion, ct);
    }
}
