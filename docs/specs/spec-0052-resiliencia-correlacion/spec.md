# Especificación: Comunicación HTTP resiliente e identificador de correlación

- **ID:** SPEC-0052
- **Módulo:** Plataforma (Gateway y BuildingBlocks)
- **Estado:** En Revisión
- **Fecha:** 2026-12-18
- **Issue:** #52 · **Depende de:** #45 (ADR-0009, `BuildingBlocks.Mensajeria`) · **Lo usan:** #47 (Cajeros → Cuentas) y #56 (Transacciones → Cuentas)

---

## 1. Propósito y Alcance

Que los microservicios se llamen entre sí **sin caerse en cadena** cuando uno falla o responde lento, y que una
operación se pueda **seguir** por el Gateway, los servicios, los eventos y las llamadas HTTP con un mismo identificador.

**Incluye:** identificador de correlación (Gateway, servicios .NET, logs, ProblemDetails, eventos y llamadas HTTP),
clientes HTTP resilientes con token de servicio, carpeta Postman "90 · Flujo completo del día" y pruebas.

**Fuera de alcance:** panel de observabilidad (Grafana, Seq), despliegue (#59), reglas de negocio de Cajeros y Cuentas.
El middleware de Node.js (Notificaciones) se coordina con #55.

---

## 2. Historias de Usuario Asociadas

- **US-01:** Como estudiante que depura un error, quiero copiar el `correlacionId` de la respuesta y encontrar esa operación en los logs de todos los servicios, para saber dónde falló.
- **US-02:** Como cajero, quiero que si Cuentas está caído el depósito falle rápido con un mensaje claro, y que el resto del sistema siga funcionando.
- **US-03:** Como desarrollador de un servicio, quiero registrar un cliente HTTP hacia otro servicio con una sola línea, con timeouts, reintentos y token incluidos.

---

## 3. Reglas de Negocio Aplicables

- **RC-01 · Identificador:** cabecera `X-Correlacion-Id` con un UUID. Si no llega o no es un UUID válido, el Gateway genera uno nuevo. Nunca se reutiliza un valor inválido (evita inyectar texto en los logs).
- **RC-02 · Propagación:** el mismo valor viaja del Gateway al servicio, del servicio a otros servicios por HTTP y en el campo `correlacionId` de los eventos (ADR-0009). Se devuelve en la respuesta y en el ProblemDetails de los errores.
- **RR-01 · Tiempos:** 3 s por intento y 10 s en total por llamada.
- **RR-02 · Reintentos:** 2, con espera exponencial, solo ante 5xx, 408 o error de red. **Nunca** ante 4xx (400, 401, 404, 409, 422).
- **RR-03 · Idempotencia:** se reintentan GET, HEAD, PUT y DELETE. Un POST **solo** se reintenta si lleva la cabecera `Idempotency-Key` (ej. el movimiento de Cuentas con `idOperacionOrigen`). Un POST sin ella podría duplicar dinero.
- **RR-04 · Circuit breaker:** se abre con 50 % de fallos en un mínimo de 10 llamadas y queda abierto 15 s. Mientras está abierto, la llamada falla de inmediato sin tocar al servicio caído.
- **RR-05 · Token de servicio:** las llamadas entre servicios llevan un JWT con rol `ROLE_SERVICIO`, que se renueva antes de vencer. Nunca se reenvía el token del usuario.

---

## 4. Criterios de Aceptación (Gherkin)

```gherkin
Característica: Correlación y resiliencia entre microservicios

  Escenario: Servicio caído (criterio del Issue #52)
    Dado el contenedor de Cuentas detenido
    Cuando el cajero registra un depósito
    Entonces recibe 503 en menos de 11 segundos
    Y GET /api/v1/cajeros/agencias sigue respondiendo 200

  Escenario: Seguimiento de una operación (criterio del Issue #52)
    Dado un depósito con X-Correlacion-Id igual a C
    Cuando busco C en los logs
    Entonces aparece en el Gateway, en Cajeros y en Cuentas

  Escenario: Petición sin identificador
    Dado una petición al Gateway sin X-Correlacion-Id
    Cuando el Gateway la recibe
    Entonces genera un UUID nuevo
    Y lo reenvía al servicio y lo devuelve en la cabecera de la respuesta

  Escenario: Identificador inválido
    Dado una petición con X-Correlacion-Id igual a "hola<script>"
    Cuando el Gateway la recibe
    Entonces lo descarta y usa un UUID nuevo

  Escenario: El error incluye el identificador
    Dado una petición con X-Correlacion-Id igual a C que termina en error
    Cuando el servicio responde con ProblemDetails
    Entonces el cuerpo incluye "correlacionId": "C"

  Escenario: Reintento ante un fallo temporal
    Dado un servicio que responde 503 y luego 200
    Cuando otro servicio lo llama con GET
    Entonces la llamada termina en 200 después de 1 reintento

  Escenario: Sin reintento ante un error del cliente
    Dado un servicio que responde 422
    Cuando otro servicio lo llama
    Entonces recibe 422 con un solo intento

  Escenario: POST sin clave de idempotencia
    Dado un servicio que responde 503 a un POST sin Idempotency-Key
    Cuando otro servicio lo llama
    Entonces recibe 503 con un solo intento

  Escenario: Circuito abierto
    Dado 10 llamadas seguidas que fallan
    Cuando llega la llamada 11 dentro de los 15 segundos
    Entonces falla de inmediato sin llegar al servicio
```

---

## 5. Diseño Técnico

### 5.1 Correlación

| Pieza | Dónde | Qué hace |
|---|---|---|
| `CorrelacionMiddleware` (Gateway) | `src/gateway/.../Middlewares/` | Lee o genera el UUID, lo escribe en la petición que YARP reenvía y en la respuesta, y lo agrega a la línea del registro de peticiones (`[correlacion <id>]`). Va antes del registro de peticiones y del rate limit, así también los 429 llevan el id |
| `Correlacion` | `BuildingBlocks.Domain` | Guarda el id de la operación actual (`AsyncLocal`), sin depender de ASP.NET. Lo leen Infrastructure y Mensajeria |
| `CorrelacionMiddleware` (servicios) | `BuildingBlocks.Infrastructure` | Activado en `UsarBaseApi()`. Mismo comportamiento que en el Gateway; si un servicio se llama directo (sin Gateway), también genera el id |
| `ManejadorExcepcionesGlobal` | `BuildingBlocks.Infrastructure` | Agrega `correlacionId` al ProblemDetails |
| `PublicadorEventos` | `BuildingBlocks.Mensajeria` | Si el evento no trae `CorrelacionId`, usa el de la operación actual |
| Logs | Gateway y servicios | El id va **dentro del mensaje**. No se activa `IncludeScopes` en la consola: imprimiría también el scope de ASP.NET con la ruta completa sin enmascarar (cédulas, cuentas), contra RG-05 de spec-0002 |

### 5.2 Clientes HTTP resilientes — `BuildingBlocks.Infrastructure/Http/`

```csharp
services.AgregarClienteServicio<IClienteCuentas, ClienteCuentas>("Cuentas"); // URL en Servicios:Cuentas
```

Registra un `HttpClient` tipado con, en este orden: `TokenServicioHandler` (JWT `ROLE_SERVICIO`), `PropagadorCorrelacionHandler`
(`X-Correlacion-Id`) y el pipeline de `Microsoft.Extensions.Http.Resilience` 10.11.1 con las reglas RR-01 a RR-04.
Capas de afuera hacia adentro: tiempo total → reintentos → circuit breaker → tiempo por intento. Los números se pueden
cambiar en la sección `Resiliencia` de appsettings (`Reintentos = 0` quita la capa de reintentos).

### 5.3 Códigos de estado
- El servicio que llama decide qué responder. `PoliticaResiliencia.EsServicioNoDisponible(excepcion)` dice si la
  excepción significa "el otro servicio no está disponible" (timeout, error de red o circuito abierto). Cajeros traduce "Cuentas no disponible" (circuito abierto, timeout o 5xx tras los reintentos) a **503**, como ya hace en #47.
