# ADR-0009: Mensajería entre microservicios con RabbitMQ y patrón Outbox

- **Estado:** Propuesto
- **Fecha:** 2026-12-18
- **Autores:** Ronald (Plataforma / DevOps) — Issue #45
- **Decisores:** Tech Lead

---

## 1. Contexto y Planteamiento del Problema

Desde la semana 7 varios servicios deben **reaccionar** a lo que pasa en otros: Auditoría registra cada depósito,
Notificaciones avisa al socio de una transferencia, etc. Si el servicio que origina la operación llama por HTTP a
cada interesado, queda acoplado a todos ellos y falla cuando cualquiera está caído.

Además hay un problema de **consistencia**: un servicio guarda la operación en PostgreSQL y luego publica el evento.
Si el proceso se cae (o el broker no responde) **entre** el `COMMIT` y la publicación, la operación queda guardada
pero el evento se pierde para siempre: Auditoría nunca se entera de un depósito real.

Necesitamos decidir (a) **qué medio** usamos para los eventos y (b) **cómo garantizamos** que no se pierdan.

---

## 2. Opciones Consideradas

### a) Medio de comunicación

| Opción | A favor | En contra |
|---|---|---|
| **HTTP directo** entre servicios | Ya lo conocemos; sin infraestructura nueva | Acopla al emisor con cada receptor; si uno cae, el emisor falla o pierde el aviso |
| **Redis Pub/Sub** | Redis ya está en `docker-compose.yml` | No guarda mensajes: si el consumidor está apagado, el mensaje se pierde |
| **Apache Kafka** | Muy alto volumen, reprocesar el historial | Pesado para 7 servicios y un equipo de estudiantes; sin plan gratuito simple |
| **RabbitMQ** | Colas durables, confirmación de publicación, enrutamiento por tema, consola web, cliente oficial para .NET y Node.js | Un servicio más que operar |

### b) Garantía de publicación

| Opción | A favor | En contra |
|---|---|---|
| **Publicar justo después de `SaveChanges`** | Simple | Pierde el evento si el proceso cae entre el guardado y la publicación |
| **Transacción distribuida (2PC)** entre PostgreSQL y RabbitMQ | Atómica en teoría | RabbitMQ no la soporta; bloqueos y complejidad altos |
| **Patrón Outbox** | El evento se guarda en la **misma transacción** que la operación; nunca hay operación sin evento | El evento llega unos segundos después; puede llegar duplicado |

---

## 3. Decisión

Elegimos **RabbitMQ** como medio y el **patrón Outbox** como garantía, implementados una sola vez en la librería
compartida `src/building-blocks/BancoChillo.BuildingBlocks.Mensajeria/` para que todos los servicios la reutilicen.

### Cómo funciona

```
 Servicio (una transacción)                    Despachador (cada 2 s)              RabbitMQ
 ┌──────────────────────────────┐            ┌────────────────────────┐        ┌──────────────────────┐
 │ INSERT operación             │            │ SELECT pendientes      │        │ exchange             │
 │ INSERT outbox_mensajes       │──COMMIT──▶ │  FOR UPDATE SKIP LOCKED│──────▶ │ banco_chillo.eventos │──▶ colas de
 │ (IPublicadorEventos.Encolar) │            │ publicar con confirm.  │        │ (topic, durable)     │    consumidores
 └──────────────────────────────┘            │ marcar publicado_en    │        └──────────────────────┘
                                             └────────────────────────┘
```

1. `Encolar(evento)` **no publica nada**: agrega una fila a `<esquema>.outbox_mensajes` en el mismo `DbContext`.
   Al hacer `SaveChanges`, la operación y su evento se guardan juntos o no se guarda ninguno.
2. `DespachadorOutbox` (un `BackgroundService`) lee cada 2 s las filas con `publicado_en IS NULL`.
   `FOR UPDATE SKIP LOCKED` evita que dos instancias del mismo servicio publiquen la misma fila.
3. Publica con **confirmación del broker** (*publisher confirms*) y mensaje persistente. Solo cuando RabbitMQ
   confirma, marca `publicado_en`. Si falla, suma `intentos`, guarda `ultimo_error` y lo reintenta en la próxima vuelta.
4. **Si RabbitMQ está caído, el servicio sigue funcionando**: las operaciones se guardan y los eventos esperan
   en la tabla hasta que el broker vuelva.

### Contrato común

- Exchange `banco_chillo.eventos`, tipo `topic`, durable. **La routing key es igual al campo `tipo`**
  (`<servicio>.<entidad>.<acción>`, ej. `cajeros.deposito.registrado`). Así un consumidor puede suscribirse a
  `cajeros.#` o a `*.*.registrado`.
- Sobre JSON: `eventoId`, `tipo`, `ocurridoEn`, `usuarioId`, `servicioOrigen`, `ipOrigen`, `correlacionId`, `datos`.
  El detalle y la tabla de quién publica qué están en el Issue #45 y en `docs/guias/13-eventos-rabbitmq.md`.
- **Nunca viajan** claves, tokens, cédulas ni números de cuenta completos (regla de oro 1 y 2 de `AGENTS.md`).
  Las cuentas van enmascaradas (`******0001`).
- Tabla `outbox_mensajes` en el esquema de cada servicio (ADR-0007): `id UUID`, `tipo`, `contenido JSONB`,
  `creado_en`, `publicado_en NULL`, `intentos`, `ultimo_error`.

---

## 4. Consecuencias

### Positivas
- **Ninguna operación queda sin su evento**, aunque el servicio o el broker se caigan.
- Los servicios quedan **desacoplados**: Cajeros no sabe quién escucha sus depósitos, y un consumidor caído no
  afecta al emisor.
- Una sola implementación en `BuildingBlocks` que todos copian (ejemplo en Cajeros: `05-outbox.sql`).

### Negativas / Trade-offs
- **Consistencia eventual:** el evento llega hasta ~2 s después de la operación (más si RabbitMQ está caído).
- **Entrega "al menos una vez":** si el despachador publica y se cae antes de marcar `publicado_en`, el evento
  se envía otra vez. *Mitigación:* todo consumidor debe ser **idempotente** usando `eventoId` (ignorar uno ya procesado).
- La tabla `outbox_mensajes` crece. *Mitigación:* las filas publicadas se pueden depurar más adelante; no son
  registros contables.
- Un servicio más que operar. En local ya está en `docker-compose.yml`; la opción para la nube (Render gratuito no
  ofrece RabbitMQ) se decide en el Issue #59 y se anotará en este ADR.
- Las reglas de reintentos para las llamadas **HTTP** entre servicios están en la sección 5 (Issue #52).

---

## 5. Llamadas HTTP entre servicios: reintentos e idempotencia (Issue #52)

Los eventos cubren lo que **puede esperar** (auditoría, notificaciones). Lo que necesita respuesta **en el momento**
(Cajeros pregunta a Cuentas si el depósito se aplicó) sigue siendo HTTP. Esas llamadas usan
`AgregarClienteServicio` de `BuildingBlocks.Infrastructure` ([spec-0052](../specs/spec-0052-resiliencia-correlacion/spec.md)).

### Decisión

| Regla | Valor | Motivo |
|---|---|---|
| Tiempo por intento / total | 3 s / 10 s | El cajero recibe respuesta rápido aunque haya reintentos |
| Reintentos | 2, espera exponencial con variación al azar | Supera fallos pasajeros sin golpear al servicio a la vez |
| Qué se reintenta | 5xx, 408, error de red o timeout | Un 4xx (400, 401, 404, 409, 422) daría el mismo error otra vez |
| Qué métodos | GET, HEAD, PUT, DELETE, OPTIONS; **POST solo con `Idempotency-Key`** | Repetir un POST sin clave podría duplicar dinero |
| Circuit breaker | Se abre con 50 % de fallos en mínimo 10 llamadas; 15 s abierto | No seguir llamando a un servicio caído; fallar rápido con 503 |
| Identidad | JWT propio con `ROLE_SERVICIO`, renovado 1 min antes de vencer | No reenviar el token del usuario |
| Seguimiento | `X-Correlacion-Id` en la llamada y `correlacionId` en los eventos | Encontrar una operación en los logs de todos los servicios |

### Idempotencia: la regla que une HTTP y eventos

Los dos caminos pueden entregar **la misma operación más de una vez**: el Outbox reenvía un evento si no recibió
confirmación, y el cliente HTTP reintenta un POST con `Idempotency-Key`. Por eso el que recibe debe reconocer la repetición:

- **Consumidor de eventos:** descarta un `eventoId` que ya procesó.
- **Endpoint HTTP que cambia dinero:** guarda la `Idempotency-Key` (en Cuentas, `idOperacionOrigen`) y, si llega otra vez,
  devuelve el resultado anterior sin aplicar nada nuevo.

### Opciones consideradas

- **Sin reintentos:** simple, pero un fallo de 1 segundo haría fallar el depósito. Descartado.
- **`AddStandardResilienceHandler` (política estándar de Microsoft):** reintenta también los POST sin clave y trata el
  429 como temporal. Descartado: preferimos una política propia, corta y explicable regla por regla.
- **Política propia con `Microsoft.Extensions.Http.Resilience` (Polly 8):** elegida.

### Consecuencias

- **Positivas:** un servicio caído no tumba a los demás; la configuración es una sola línea y es igual en todos los servicios.
- **Negativas:** cada servicio que llama debe traducir "no disponible" (`PoliticaResiliencia.EsServicioNoDisponible`) a 503;
  los servicios que **reciben** un POST con `Idempotency-Key` deben implementar la deduplicación, o los reintentos no son seguros.
- **Seguridad:** los servicios pueden firmar tokens `ROLE_SERVICIO` porque comparten el secreto JWT (HMAC). Si en el futuro
  se separan los secretos, los tokens de servicio deberán emitirse desde Auth.
