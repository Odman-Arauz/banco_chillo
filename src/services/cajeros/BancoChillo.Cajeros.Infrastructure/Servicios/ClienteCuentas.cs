using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.BuildingBlocks.Security;
using BancoChillo.Cajeros.Application.Operaciones;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace BancoChillo.Cajeros.Infrastructure.Servicios;

public sealed class ClienteCuentas(
    HttpClient http,
    IGeneradorTokenJwt generadorToken,
    ILogger<ClienteCuentas> logger) : IClienteCuentas
{
    private const string RolServicio = "ROLE_SERVICIO";
    private const string MensajeServicioNoDisponible =
        "No se pudo confirmar la operación. Reintente con la misma clave";

    private static readonly JsonSerializerOptions JsonOpciones = new(JsonSerializerDefaults.Web);

    public async Task<CuentaConsultadaDto?> ObtenerCuentaAsync(string numeroCuenta, CancellationToken ct)
    {
        using var peticion = CrearPeticion(HttpMethod.Get, $"api/v1/cuentas/{Uri.EscapeDataString(numeroCuenta)}");
        using var respuesta = await EnviarAsync(peticion, ct);

        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (respuesta.StatusCode is HttpStatusCode.UnprocessableEntity or HttpStatusCode.BadRequest)
        {
            var detalle = await LeerDetalleAsync(respuesta, ct);
            throw new ExcepcionDominio(detalle ?? "No fue posible consultar la cuenta solicitada.");
        }

        if (!respuesta.IsSuccessStatusCode)
        {
            logger.LogWarning("El servicio Cuentas respondió {Estado} al consultar cuenta.", (int)respuesta.StatusCode);
            throw new ExcepcionServicioNoDisponible(MensajeServicioNoDisponible);
        }

        return await respuesta.Content.ReadFromJsonAsync<CuentaConsultadaDto>(JsonOpciones, ct)
               ?? throw new ExcepcionServicioNoDisponible(MensajeServicioNoDisponible);
    }

    public async Task<MovimientoCuentaDto> RegistrarMovimientoAsync(
        string numeroCuenta,
        SolicitudMovimientoCuenta solicitud,
        CancellationToken ct)
    {
        using var peticion = CrearPeticion(
            HttpMethod.Post,
            $"api/v1/cuentas/{Uri.EscapeDataString(numeroCuenta)}/movimientos");
        peticion.Content = JsonContent.Create(solicitud, options: JsonOpciones);

        using var respuesta = await EnviarAsync(peticion, ct);

        if (respuesta.StatusCode is HttpStatusCode.Created or HttpStatusCode.OK)
        {
            return await respuesta.Content.ReadFromJsonAsync<MovimientoCuentaDto>(JsonOpciones, ct)
                   ?? throw new ExcepcionServicioNoDisponible(MensajeServicioNoDisponible);
        }

        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            throw new ExcepcionNoEncontrado("Cuenta", numeroCuenta);
        }

        if (respuesta.StatusCode == HttpStatusCode.Conflict)
        {
            var detalleConflicto = await LeerDetalleAsync(respuesta, ct);
            throw new ExcepcionConflicto(detalleConflicto ?? "Conflicto al registrar el movimiento en la cuenta.");
        }

        if (respuesta.StatusCode is HttpStatusCode.UnprocessableEntity or HttpStatusCode.BadRequest)
        {
            var detalleNegocio = await LeerDetalleAsync(respuesta, ct);
            throw new ExcepcionDominio(detalleNegocio ?? "La cuenta rechazó el movimiento solicitado.");
        }

        logger.LogWarning(
            "El servicio Cuentas respondió {Estado} al registrar movimiento {OperacionId}.",
            (int)respuesta.StatusCode,
            solicitud.IdOperacionOrigen);
        throw new ExcepcionServicioNoDisponible(MensajeServicioNoDisponible);
    }

    private HttpRequestMessage CrearPeticion(HttpMethod metodo, string rutaRelativa)
    {
        var token = generadorToken.Generar(Guid.Empty, "servicio-cajeros", [RolServicio]);
        var peticion = new HttpRequestMessage(metodo, rutaRelativa);
        peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return peticion;
    }

    private async Task<HttpResponseMessage> EnviarAsync(HttpRequestMessage peticion, CancellationToken ct)
    {
        try
        {
            return await http.SendAsync(peticion, ct);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning("Tiempo de espera agotado al comunicarse con el servicio Cuentas.");
            throw new ExcepcionServicioNoDisponible(MensajeServicioNoDisponible);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Error de red al comunicarse con el servicio Cuentas.");
            throw new ExcepcionServicioNoDisponible(MensajeServicioNoDisponible);
        }
    }

    private static async Task<string?> LeerDetalleAsync(HttpResponseMessage respuesta, CancellationToken ct)
    {
        try
        {
            var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>(JsonOpciones, ct);
            return string.IsNullOrWhiteSpace(problema?.Detail) ? null : problema.Detail;
        }
        catch
        {
            return null;
        }
    }
}
