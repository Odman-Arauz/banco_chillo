# Plan de Implementación: Comunicación HTTP resiliente e identificador de correlación

- **Especificación:** SPEC-0052
- **Estimación:** 3 días

---

## 1. Archivos por capa

- [x] **Gateway:** `Middlewares/CorrelacionMiddleware.cs`; `Program.cs` (orden de middlewares); `RegistroPeticionesMiddleware` agrega el id a su línea de log.
- [x] **BuildingBlocks.Domain:** `Correlacion.cs` (id actual con `AsyncLocal`).
- [x] **BuildingBlocks.Infrastructure:**
  - `CorrelacionMiddleware.cs` (también escribe una línea de log por petición, sin `/health`) y su activación en `UsarBaseApi()`; el id dentro de los mensajes de log.
  - `ManejadorExcepcionesGlobal.cs`: `correlacionId` en el ProblemDetails.
  - `Http/ExtensionesClienteServicio.cs` (`AgregarClienteServicio`), `Http/TokenServicioHandler.cs`, `Http/PropagadorCorrelacionHandler.cs`, `Http/PoliticaResiliencia.cs`.
  - Paquete `Microsoft.Extensions.Http.Resilience`.
- [x] **BuildingBlocks.Security:** `RolesBancarios.Servicio = "ROLE_SERVICIO"`.
- [x] **BuildingBlocks.Mensajeria:** `PublicadorEventos` completa `CorrelacionId`.
- [ ] **Cajeros:** reemplazar el `HttpClient` de `ClienteCuentas` por `AgregarClienteServicio` cuando #78 (Josué) esté en `develop`. Sin cambiar sus reglas.
- [ ] **docs:** ✅ ADR-0009 (sección de reintentos HTTP e idempotencia); `docs/postman/` carpeta "90 · Flujo completo del día".
- [ ] **Node (Notificaciones):** middleware equivalente, coordinado con Mateo en #55.

## 2. Estrategia de Pruebas

- **Unitarias (BuildingBlocks.Tests):** con un `HttpMessageHandler` falso que devuelve respuestas programadas: reintenta ante 503 y termina bien · no reintenta un 422 · no reintenta un POST sin `Idempotency-Key` · respeta el timeout · el circuito se abre · el token de servicio se reutiliza y se renueva.
- **Integración (Gateway.Tests):** id generado si falta · id recibido se conserva · id inválido se reemplaza · el id llega al servicio de destino.
- **Manual con Docker:** los dos escenarios del Issue (Cuentas detenido, y búsqueda del id en los logs de 3 servicios).
