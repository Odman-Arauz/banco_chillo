using BancoChillo.Cajeros.Application.Operaciones;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace BancoChillo.Cajeros.Api.ManejoErrores;

/// <summary>
/// Maneja códigos HTTP específicos de Cajeros (403 autorización de supervisor y 503 servicio Cuentas no disponible)
/// en formato RFC 7807 antes del manejador global compartido.
/// </summary>
public sealed class ManejadorExcepcionesCajeros : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception excepcion, CancellationToken ct)
    {
        var (estado, titulo) = excepcion switch
        {
            ExcepcionAutorizacionRequerida => (StatusCodes.Status403Forbidden, "Autorización requerida"),
            ExcepcionServicioNoDisponible => (StatusCodes.Status503ServiceUnavailable, "Servicio no disponible"),
            _ => (0, string.Empty),
        };

        if (estado == 0)
        {
            return false;
        }

        var problema = new ProblemDetails
        {
            Status = estado,
            Title = titulo,
            Detail = excepcion.Message,
            Instance = http.Request.Path,
        };

        http.Response.StatusCode = estado;
        await http.Response.WriteAsJsonAsync(problema, ct);
        return true;
    }
}
