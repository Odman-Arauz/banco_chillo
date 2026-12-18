# Especificación: Transferencias internas idempotentes y estado de cuenta

- **ID:** SPEC-0056
- **Módulos:** Cuentas y Transacciones
- **Estado:** Borrador
- **Fecha:** 2026-12-17
- **Issue:** #56

---

## 1. Propósito y Alcance

Permitir transferencias internas entre socios y consultar sus cuentas y movimientos, con idempotencia ante
reintentos y sin permitir que un servicio distinto de Cuentas modifique saldos. Cuentas debita y acredita ambas
cuentas en una sola transacción PostgreSQL; Transacciones conserva el resultado, la clave de idempotencia y el
evento Outbox en una transacción propia.

Esta entrega solo permite transferencias internas. SPI, bloqueo de cuentas y cambios a otros microservicios quedan
fuera de alcance. La integración con el cliente HTTP resiliente compartido debe conservarse detrás de un contrato
de cliente de Cuentas para poder conectarse a #52 sin duplicar lógica transversal.

## 2. Historias de Usuario Asociadas

- **US-01:** Como socio, quiero transferir fondos a otra cuenta del banco sin que un reintento debite dos veces.
- **US-02:** Como socio, quiero consultar mis cuentas y movimientos paginados para verificar mis operaciones.
- **US-03:** Como Administración, quiero consultar transferencias y enlazar un socio con su usuario autenticado.

## 3. Reglas de Negocio

- **RN-056.1:** Solo Cuentas cambia saldos; una transferencia interna debita y acredita con los dos movimientos dentro
  de una sola transacción.
- **RN-056.2:** Cuentas bloquea ambas cuentas en orden ascendente de número para evitar interbloqueos.
- **RN-056.3:** La clave `Idempotency-Key` identifica una petición. La misma clave y el mismo hash devuelven la
  respuesta persistida; la misma clave con otro hash devuelve 409.
- **RN-056.4:** El `idOperacionOrigen` enviado a Cuentas es determinista a partir de la clave de idempotencia.
- **RN-056.5:** El origen debe pertenecer al usuario autenticado. Una cuenta ajena devuelve 403.
- **RN-056.6:** La transferencia se inserta en estado final `COMPLETADA` o `RECHAZADA`; nunca se actualiza ni elimina.
- **RN-056.7:** Un rechazo por saldo insuficiente se persiste como `RECHAZADA`. Una falla de red no se persiste y
  devuelve 503 para que el cliente reintente con la misma clave.
- **RN-056.8:** Las transferencias interbancarias devuelven 422 con el mensaje «Disponible próximamente».
- **RN-056.9:** Los eventos de transferencia completada incluyen usuarios de origen y destino, pero no incluyen
  cédulas, tokens, claves ni números completos de cuenta.
- **RN-056.10:** El socio sin `usuario_id` vinculado recibe una lista vacía al consultar `/mias`.
- **RN-056.11:** Los movimientos se consultan con filtros opcionales de fecha y tipo, paginación y autorización del
  titular, Administración o `ROLE_CAJERO`.

## 4. Criterios de Aceptación

```gherkin
Escenario: Transferencia interna
  Dada la cuenta 2200000001 con 1250.50 y la 2200000003 con 875.25
  Cuando el socio transfiere 100.00 de la primera a la segunda
  Entonces los saldos son 1150.50 y 975.25
  Y existen un DEBITO y un CREDITO con el mismo id_operacion_origen

Escenario: Reintento idempotente
  Dada una transferencia completada con la clave K
  Cuando se repite la petición con K y los mismos datos
  Entonces se devuelve la respuesta original sin volver a mover saldos

Escenario: Clave reutilizada con otra petición
  Dada una transferencia registrada con la clave K
  Cuando se envía otra petición con K y datos distintos
  Entonces se responde HTTP 409

Escenario: Cuenta de origen ajena
  Dado un socio autenticado que no es titular de la cuenta de origen
  Cuando solicita la transferencia
  Entonces se responde HTTP 403 y no se modifica ningún saldo

Escenario: Cuentas no disponible
  Cuando falla la comunicación con Cuentas
  Entonces se responde HTTP 503 y no se guarda transferencia, clave ni evento

Escenario: Historial de movimientos
  Dado un socio titular de la cuenta
  Cuando consulta movimientos por fechas, tipo y página
  Entonces recibe solo los movimientos coincidentes con metadatos de paginación

Escenario: Socio sin usuario enlazado
  Cuando consulta GET /api/v1/cuentas/mias
  Entonces recibe HTTP 200 con una lista vacía
```

## 5. Contratos HTTP

### Cuentas

| Método | Ruta | Autorización | Resultado |
|---|---|---|---|
| POST | `/api/v1/cuentas/transferencias-internas` | Solo `ROLE_SERVICIO` | 200 con ambos movimientos; 404 / 409 / 422 |
| GET | `/api/v1/cuentas/mias` | `ROLE_SOCIO` | 200 con las cuentas del usuario |
| GET | `/api/v1/cuentas/{numero}/movimientos` | Titular, Administración o `ROLE_CAJERO` | 200 / 403 / 404 |
| PUT | `/api/v1/cuentas/socios/{id}/usuario` | Administración | 200 / 404 / 409 |

El POST de movimientos existente agrega `socioUsuarioId` a su respuesta para el evento consumidor.

### Transacciones

| Método | Ruta | Autorización | Resultado |
|---|---|---|---|
| POST | `/api/v1/transacciones/transferencias` | `ROLE_SOCIO`; requiere `Idempotency-Key` UUID | 201 / 400 / 403 / 409 / 422 / 503 |
| GET | `/api/v1/transacciones/transferencias` | `ROLE_SOCIO`, solo las propias | 200 paginado |
| GET | `/api/v1/transacciones/transferencias/{id}` | Titular o Administración | 200 / 404 |

El cuerpo POST contiene `cuentaOrigen`, `cuentaDestino`, `tipo`, `monto` y `concepto`. El único tipo habilitado es
`INTERNA`. Las respuestas idempotentes conservan el código y cuerpo originales.

## 6. Persistencia y Eventos

- Las tablas `transferencias` y `claves_idempotencia` pertenecen únicamente a `transacciones_bc`.
- `transferencias` se inserta con estado final y permanece append-only.
- `claves_idempotencia` guarda SHA-256 de la petición, código y cuerpo originales.
- `outbox` guarda el sobre común de eventos y `datos` con los identificadores de usuario de origen y destino.
- El evento `transacciones.transferencia.completada` se inserta en la misma transacción de Transacciones que la
  transferencia y la clave.
- La transferencia incluye dos movimientos append-only en `cuentas_bc`, guardados junto con ambos saldos.

## 7. Fuera de Alcance

Transferencias SPI/interbancarias, bloqueo o cierre de cuentas, UI PWA y cambios a Auth, Cajeros, Gateway u otros
servicios. La activación del cliente HTTP compartido depende de #52; no se modifica BuildingBlocks en este Issue.
