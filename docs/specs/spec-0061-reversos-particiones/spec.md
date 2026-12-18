# SPEC-0061: Reverso de operaciones y particionamiento de auditoría

- **Issue:** #61
- **Módulos:** Cajeros y Auditoría
- **Dependencia:** SPEC-0054 / PR #79
- **Estado:** Borrador
- **Fecha:** 2026-12-17

## 1. Propósito y alcance

Permitir corregir depósitos y retiros de ventanilla sin modificar asientos ejecutados, y preparar la bitácora de auditoría para crecer mediante particiones mensuales. La verificación de integridad recorrerá la cadena en lotes acotados.

Incluye el endpoint de reverso de Cajeros, la migración idempotente de la bitácora, deduplicación de eventos independiente de las particiones, y paginación interna de la verificación. No incluye archivado de particiones antiguas ni cambios a otros emisores.

## 2. Historia de usuario

- **US-01:** Como supervisor de caja, quiero reversar una operación errónea aún asociada a una sesión abierta, para registrar el asiento contrario sin alterar el original.
- **US-02:** Como auditor, quiero conservar la cadena íntegra al particionar la bitácora y verificarla por lotes, para mantener trazabilidad sin cargar toda la tabla en memoria.

## 3. Reglas de negocio

- **RN-01:** Un reverso inserta una operación opuesta por el mismo importe, en la misma sesión y cuenta; el original permanece inmutable.
- **RN-02:** Solo `ROLE_SUPERVISOR_CAJA` puede reversar; el supervisor debe ser distinto al cajero original y declarar un motivo de hasta 300 caracteres.
- **RN-03:** La sesión debe seguir `ABIERTA`. Una sesión cerrada, un reverso como objetivo, saldo insuficiente de cuenta o gaveta, o una regla contable incumplida devuelve 422.
- **RN-04:** Cada operación original admite un único reverso. Reintentos con la misma clave de idempotencia y datos iguales devuelven el mismo comprobante; clave o datos incompatibles devuelven 409.
- **RN-05:** El reverso bloquea la sesión, confirma el movimiento en Cuentas, registra operación y outbox en la misma transacción local y conserva la idempotencia del movimiento externo.
- **RN-06:** La bitácora particionada usa `(id, fecha_timestamp)` como clave primaria; los eventos procesados se deduplican en `eventos_procesados(evento_id)` dentro de la transacción que inserta el registro.
- **RN-07:** La migración preserva los identificadores, el orden/hash existente, ajusta la secuencia y crea particiones de diciembre de 2026 a junio de 2027 más una partición `DEFAULT`; puede repetirse sin alterar una tabla ya particionada.
- **RN-08:** La verificación lee lotes ordenados por `id`, de 1000 como máximo, y devuelve `registrosRevisados`, incluido el registro alterado si detecta corrupción.
- **RN-09:** Los routing keys `cajeros.operacion.reversada`, `auth.usuario.modificado` y `creditos.solicitud.resuelta` deben mapearse a tipos de auditoría permitidos.
- **RN-10:** No existe `PUT` sobre una operación ejecutada: el movimiento es un asiento append-only con efectos contables; corregirlo requiere un nuevo asiento contrario enlazado, nunca editar el original.

## 4. Criterios de aceptación

```gherkin
Escenario: Reversar un depósito en sesión abierta
  Dado un depósito de 500.00 en una sesión ABIERTA
  Cuando un supervisor distinto del cajero lo reversa con motivo
  Entonces se registra un RETIRO de 500.00 en la misma sesión y cuenta
  Y el saldo de la cuenta y la gaveta vuelven a su valor anterior
  Y el depósito original no cambia

Escenario: Reversar un retiro en sesión abierta
  Dado un retiro de una operación original
  Cuando el supervisor la reversa
  Entonces se registra un DEPOSITO por el mismo importe

Escenario: Solicitud de reverso inválida
  Dado un reverso repetido, un reverso de otro reverso, una sesión cerrada,
       el mismo cajero como supervisor, o saldo insuficiente de cuenta o gaveta
  Cuando se intenta reversar
  Entonces un segundo reverso del original responde 409
  Y el mismo cajero responde 403
  Y los demás incumplimientos de negocio responden 422

Escenario: Particionar y verificar la bitácora
  Dado una bitácora íntegra con registros
  Cuando ejecuto el script dos veces y verifico la cadena
  Entonces se preservan ids y hashes, `integra` es true y se informa `registrosRevisados`

Escenario: Corrupción en el segundo lote
  Dado una bitácora con más de 1000 registros
  Cuando el registro del lote siguiente fue alterado
  Entonces la verificación informa `integra = false`, su id y el total revisado
```

## 5. Contratos HTTP

`POST /api/v1/cajeros/operaciones/{id}/reverso`

- **Rol:** `ROLE_SUPERVISOR_CAJA`
- **Request:** `{ "motivo": "..." }` y encabezado `Idempotency-Key` UUID.
- **Respuesta:** 201 con el comprobante de la operación opuesta.
- **Errores:** 400 validación, 401 sin autenticación, 403 rol no autorizado o mismo cajero, 404 operación inexistente, 409 ya reversada/idempotencia incompatible, 422 sesión cerrada, saldo insuficiente o reverso inválido, 503 servicio Cuentas no disponible.

`GET /api/v1/auditoria/verificacion` conserva su contrato y agrega `registrosRevisados` a la respuesta.

## 6. Decisión contable sobre PUT

La práctica solicita demostrar una actualización (PUT), pero una operación financiera ejecutada es un asiento inmutable. Un PUT reemplazaría o borraría el historial y dejaría sin explicar sus efectos externos; por eso la corrección se registra como un nuevo movimiento contrario enlazado al original. Esta es la explicación que debe consignarse en la Parte 8 del informe.
