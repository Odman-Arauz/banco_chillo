using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.BuildingBlocks.Security;
using BancoChillo.Transacciones.Application.Transferencias;

namespace BancoChillo.Transacciones.Infrastructure.Http;

public sealed class ClienteCuentasHttp(HttpClient cliente, IGeneradorTokenJwt generadorToken)
    : IClienteCuentas
{
    private static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web);

    public async Task<CuentaRemotaDto> ObtenerCuentaAsync(
        string numero,
        Guid correlacionId,
        CancellationToken ct)
    {
        using var solicitud = CrearSolicitud(
            HttpMethod.Get,
            $"/api/v1/cuentas/{Uri.EscapeDataString(numero)}",
            correlacionId);
        using var respuesta = await EnviarAsync(solicitud, ct);
        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            throw new ExcepcionNoEncontrado("Cuenta", numero);
        }

        if (!respuesta.IsSuccessStatusCode)
        {
            throw new ExcepcionServicioNoDisponible("El servicio Cuentas no pudo consultar la cuenta.");
        }

        return await respuesta.Content.ReadFromJsonAsync<CuentaRemotaDto>(OpcionesJson, ct)
               ?? throw new ExcepcionServicioNoDisponible(
                   "El servicio Cuentas devolvió una respuesta de cuenta vacía.");
    }

    public async Task<ResultadoTransferenciaCuentas> TransferirInternamenteAsync(
        SolicitudTransferenciaInternaCuentas solicitudCuentas,
        Guid correlacionId,
        CancellationToken ct)
    {
        using var solicitud = CrearSolicitud(
            HttpMethod.Post,
            "/api/v1/cuentas/transferencias-internas",
            correlacionId);
        solicitud.Content = JsonContent.Create(solicitudCuentas, options: OpcionesJson);
        using var respuesta = await EnviarAsync(solicitud, ct);

        if (respuesta.IsSuccessStatusCode)
        {
            var resultado = await respuesta.Content.ReadFromJsonAsync<RespuestaTransferenciaCuentas>(
                OpcionesJson, ct);
            return resultado is null
                ? throw new ExcepcionServicioNoDisponible(
                    "El servicio Cuentas devolvió una respuesta de transferencia vacía.")
                : new ResultadoTransferenciaCuentas(
                    resultado.MovimientoDebitoId,
                    resultado.SaldoOrigen,
                    resultado.MovimientoCreditoId,
                    resultado.SaldoDestino,
                    resultado.SocioUsuarioIdOrigen,
                    resultado.SocioUsuarioIdDestino,
                    resultado.EsRepetido,
                    false,
                    null);
        }

        if (respuesta.StatusCode == HttpStatusCode.UnprocessableEntity)
        {
            var detalle = await LeerDetalleAsync(respuesta, ct);
            if (string.Equals(detalle, "Saldo insuficiente.", StringComparison.Ordinal))
            {
                return new ResultadoTransferenciaCuentas(
                    null, null, null, null, null, null, false, true, detalle);
            }

            throw new ExcepcionDominio(detalle ?? "La transferencia no cumple una regla de negocio.");
        }

        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            throw new ExcepcionNoEncontrado("Cuenta", solicitudCuentas.NumeroDestino);
        }

        if (respuesta.StatusCode == HttpStatusCode.Conflict)
        {
            throw new ExcepcionConflicto("La operación ya fue registrada con datos distintos.");
        }

        throw new ExcepcionServicioNoDisponible(
            "El servicio Cuentas no pudo registrar la transferencia.");
    }

    private HttpRequestMessage CrearSolicitud(HttpMethod metodo, string ruta, Guid correlacionId)
    {
        var solicitud = new HttpRequestMessage(metodo, ruta);
        var token = generadorToken.Generar(
            Guid.Empty,
            "servicio-transacciones",
            [RolesBancarios.Servicio]);
        solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        solicitud.Headers.Add("X-Correlacion-Id", correlacionId.ToString());
        return solicitud;
    }

    private async Task<HttpResponseMessage> EnviarAsync(
        HttpRequestMessage solicitud,
        CancellationToken ct)
    {
        try
        {
            return await cliente.SendAsync(solicitud, ct);
        }
        catch (HttpRequestException)
        {
            throw new ExcepcionServicioNoDisponible("El servicio Cuentas no está disponible.");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new ExcepcionServicioNoDisponible(
                "La comunicación con Cuentas agotó el tiempo de espera.");
        }
    }

    private static async Task<string?> LeerDetalleAsync(
        HttpResponseMessage respuesta,
        CancellationToken ct)
    {
        try
        {
            using var documento = await JsonDocument.ParseAsync(
                await respuesta.Content.ReadAsStreamAsync(ct),
                cancellationToken: ct);
            return documento.RootElement.TryGetProperty("detail", out var detalle)
                ? detalle.GetString()
                : null;
        }
        catch (JsonException)
        {
            throw new ExcepcionServicioNoDisponible(
                "El servicio Cuentas devolvió un error con formato inválido.");
        }
    }

    private sealed record RespuestaTransferenciaCuentas(
        Guid? MovimientoDebitoId,
        decimal? SaldoOrigen,
        Guid? MovimientoCreditoId,
        decimal? SaldoDestino,
        Guid? SocioUsuarioIdOrigen,
        Guid? SocioUsuarioIdDestino,
        bool EsRepetido);
}
