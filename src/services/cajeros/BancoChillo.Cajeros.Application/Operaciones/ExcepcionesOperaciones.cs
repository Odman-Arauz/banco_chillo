namespace BancoChillo.Cajeros.Application.Operaciones;

/// <summary>Falta autorización de supervisor o la autorización/sesión no es válida para el usuario. Responde HTTP 403.</summary>
public sealed class ExcepcionAutorizacionRequerida(string mensaje) : Exception(mensaje);

/// <summary>Un servicio externo requerido (Cuentas) no respondió a tiempo. Responde HTTP 503.</summary>
public sealed class ExcepcionServicioNoDisponible(string mensaje) : Exception(mensaje);
