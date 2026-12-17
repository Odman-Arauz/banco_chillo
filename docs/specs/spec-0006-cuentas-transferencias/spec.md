# Especificación: Cuentas, movimientos y transferencias con libro mayor inmutable

- **ID:** SPEC-0006
- **Módulos:** Cuentas y Transacciones
- **Estado:** Borrador
- **Fecha:** 2026-11-29
- **Issues:** #26 y #49

---

## 1. Propósito y Alcance

Definir la persistencia PostgreSQL de socios, cuentas, movimientos, transferencias e idempotencia. Cada
microservicio es dueño de su esquema (`cuentas_bc` o `transacciones_bc`). El saldo disponible nunca puede
ser negativo y los movimientos y transferencias confirmados son append-only. El microservicio Cuentas es el
único que modifica saldos: abrirá cuentas con saldo cero y registrará créditos y débitos de forma atómica e
idempotente. Las transferencias quedan fuera de esta entrega.

## 2. Reglas de Negocio

- **RN-026.1:** `cuentas_bc.cuentas.saldo_disponible` no puede ser menor que cero.
- **RN-026.2:** Los movimientos de apertura representan saldos preexistentes y de las semillas; las cuentas abiertas
  por la API empiezan en cero y reciben dinero mediante un movimiento posterior.
- **RN-026.3:** Los movimientos y transferencias son append-only; PostgreSQL rechaza `UPDATE`, `DELETE` y `TRUNCATE`.
- **RN-026.4:** Una transferencia referencia cuentas por número, sin claves foráneas entre esquemas.
- **RN-026.5:** El origen y destino de una transferencia deben ser diferentes.
- **RN-026.6:** Una clave de idempotencia identifica una sola transferencia y conserva la respuesta original.
- **RN-026.7:** Cuando se implemente la lógica transaccional, una transferencia interna registra el débito, crédito y
  sus dos movimientos en una única transacción de base de datos.
- **RN-026.8:** Las semillas son ficticias, idempotentes y nunca sobrescriben movimientos ya registrados.
- **RN-049.1:** Una cuenta creada por la API empieza con ambos saldos en cero; el dinero ingresa por un movimiento.
- **RN-049.2:** Cada movimiento modifica ambos saldos e incrementa `version`, en la misma transacción que inserta el
  movimiento.
- **RN-049.3:** Un `id_operacion_origen` no nulo solo puede repetirse para la misma cuenta y tipo de movimiento.
  Repetir la solicitud con los mismos datos devuelve el movimiento original; cambiar el monto produce HTTP 409.
- **RN-049.4:** Solo `ROLE_SERVICIO` puede registrar movimientos. Los roles humanos no pueden alterar saldos
  directamente.
- **RN-049.5:** El importe debe ser positivo y tener como máximo dos decimales. No se redondean importes en silencio.
- **RN-049.6:** El registro bloquea la fila de la cuenta dentro de una transacción. `version` permanece como token de
  concurrencia; ante `DbUpdateConcurrencyException` se vuelve a leer y se reintenta hasta tres veces.
- **RN-049.7:** Las cuentas abiertas por API reciben números consecutivos desde `2200000100`; los números y saldos
  de las semillas existentes se conservan.

## 3. Modelo Entidad-Relación

```mermaid
erDiagram
    SOCIOS ||--o{ CUENTAS : posee
    TIPOS_CUENTA ||--o{ CUENTAS : clasifica
    CUENTAS ||--o{ MOVIMIENTOS : registra
    TRANSFERENCIAS }o..o{ CUENTAS : "referencia lógica por número"
    TRANSFERENCIAS ||--o| CLAVES_IDEMPOTENCIA : identifica

    SOCIOS {
        uuid id PK
        varchar identificacion UK
        varchar nombres
        varchar apellidos
        varchar correo
        varchar telefono
        date fecha_nacimiento
        uuid usuario_id UK "ref. lógica auth_bc.usuarios"
        varchar estado
        timestamptz creado_en
        timestamptz actualizado_en
    }
    TIPOS_CUENTA {
        serial id PK
        varchar codigo UK
        varchar nombre
        numeric tasa_interes_anual
    }
    CUENTAS {
        uuid id PK
        varchar numero UK
        uuid socio_id FK
        int tipo_cuenta_id FK
        numeric saldo_disponible
        numeric saldo_contable
        varchar estado
        timestamptz fecha_apertura
        int version
    }
    MOVIMIENTOS {
        uuid id PK
        uuid cuenta_id FK
        varchar tipo
        numeric monto
        numeric saldo_resultante
        varchar referencia
        varchar origen
        uuid id_operacion_origen
        timestamptz creado_en
    }
    TRANSFERENCIAS {
        uuid id PK
        uuid clave_idempotencia UK
        varchar cuenta_origen
        varchar cuenta_destino
        varchar banco_destino
        varchar tipo
        numeric monto
        varchar concepto
        varchar estado
        varchar motivo_rechazo
        uuid solicitado_por
        timestamptz creado_en
    }
    CLAVES_IDEMPOTENCIA {
        uuid clave PK
        varchar endpoint
        char hash_peticion
        int codigo_respuesta
        jsonb cuerpo_respuesta
        timestamptz creado_en
        timestamptz expira_en
    }
```

## 4. Criterios de Aceptación

```gherkin
Escenario: Rechazar saldo disponible negativo
  Cuando se intenta guardar una cuenta con saldo_disponible igual a -1
  Entonces PostgreSQL rechaza la operación por la restricción CHECK

Escenario: Mantener inmutable el libro mayor
  Cuando se intenta eliminar o actualizar un movimiento
  Entonces PostgreSQL rechaza la operación por el trigger append-only

Escenario: Mantener inmutables las transferencias confirmadas
  Cuando se intenta eliminar o actualizar una transferencia
  Entonces PostgreSQL rechaza la operación por el trigger append-only

Escenario: Rechazar una clave de idempotencia duplicada
  Dado que ya existe una transferencia con la clave K
  Cuando se intenta insertar otra transferencia con la clave K
  Entonces PostgreSQL rechaza la operación por la restricción UNIQUE

Escenario: Rechazar transferencia a la misma cuenta
  Cuando cuenta_origen y cuenta_destino son iguales
  Entonces PostgreSQL rechaza la operación por la restricción CHECK
```

## 5. Contrato del microservicio Cuentas (Issue #49)

### Abrir una cuenta

```http
POST /api/v1/cuentas
Authorization: Bearer <token de ROLE_ADMIN, ROLE_SUPERADMIN o ROLE_CAJERO>
Content-Type: application/json

{ "socioId": "uuid", "tipoCuentaId": 1 }
```

La cuenta se crea `ACTIVA`, con `saldoDisponible` y `saldoContable` iguales a `0.00`, y usa el siguiente número de
la secuencia `cuentas_bc.seq_numero_cuenta`. Un socio no activo produce 422 y un tipo inexistente produce 404.

### Consultar cuenta y titular

```http
GET /api/v1/cuentas/{numero}
Authorization: Bearer <token de ROLE_ADMIN, ROLE_SUPERADMIN, ROLE_CAJERO o ROLE_SERVICIO>
```

Respuesta 200:

```json
{
  "numero": "2200000001",
  "estado": "ACTIVA",
  "tipo": "AHORROS",
  "saldoDisponible": 1250.50,
  "titular": "Socio Demo Uno Prueba Uno",
  "identificacionTitular": "3000000061"
}
```

### Registrar crédito o débito

```http
POST /api/v1/cuentas/{numero}/movimientos
Authorization: Bearer <token de ROLE_SERVICIO>
Content-Type: application/json

{
  "tipo": "CREDITO",
  "monto": 100.00,
  "referencia": "Depósito en ventanilla",
  "origen": "VENTANILLA",
  "idOperacionOrigen": "uuid"
}
```

La respuesta es 201 para el primer registro y 200 para un reintento idéntico. Ambas respuestas contienen
`{ "movimientoId": "uuid", "saldoResultante": 1350.50 }`. Un reintento con diferente monto responde 409. El débito
resta el importe; un saldo insuficiente, una cuenta bloqueada/cerrada o un importe inválido responden 422.

## 6. Criterios de Aceptación del Issue #49

```gherkin
Escenario: Crear cuenta sin saldo inicial
  Dado un socio ACTIVO y un tipo de cuenta existente
  Cuando Administración o un cajero crea la cuenta
  Entonces recibe HTTP 201 con una cuenta ACTIVA y saldoDisponible 0.00

Escenario: Reintento idempotente
  Dado un crédito de 100.00 con idOperacionOrigen X ya registrado
  Cuando llega otra vez la misma petición
  Entonces responde HTTP 200 con el mismo movimiento
  Y el saldo no cambia

Escenario: Reutilizar idempotencia con otro monto
  Dado un movimiento con idOperacionOrigen X ya registrado
  Cuando llega otra petición para la misma cuenta y tipo con monto distinto
  Entonces responde HTTP 409

Escenario: Cajero no puede modificar el saldo
  Dado un token con ROLE_CAJERO
  Cuando envía POST /api/v1/cuentas/2200000001/movimientos
  Entonces recibe HTTP 403 y el saldo no cambia

Escenario: Débitos concurrentes
  Dada una cuenta con saldo 500.00
  Cuando se solicitan simultáneamente diez débitos de 100.00
  Entonces exactamente cinco son aceptados y el saldo final es 0.00
```

## 7. Archivos y Verificación Local

- `database/schema/02-cuentas/01-cuentas-schema.sql`: socios, tipos, cuentas y movimientos.
- `database/schema/02-cuentas/02-movimientos-idempotencia.sql`: índice único parcial y secuencia de números.
- `database/schema/04-transacciones/01-transacciones-schema.sql`: transferencias y claves de idempotencia.
- `database/seeds/03-cuentas-demo.sql`: tres tipos de cuenta, cinco socios, ocho cuentas y ocho movimientos de apertura.

Los scripts se ejecutan en orden alfabético desde `database/docker-init/00-ejecutar-scripts.sh`. Ejecutar dos veces
el script de idempotencia y comprobar que no falla. Con PostgreSQL disponible, verificar el índice y la secuencia,
probar el flujo HTTP por el Gateway y ejecutar diez débitos simultáneos de 100.00 sobre 500.00: deben aceptarse
exactamente cinco y el saldo final debe ser 0.00. Para las tablas append-only existentes, intentar `UPDATE`/`DELETE`
en movimientos y transferencias, y comprobar que el `CHECK` de saldo y la unicidad de `clave_idempotencia`
rechazan los datos inválidos.
