# Especificación: Esquemas de cuentas y transferencias con libro mayor inmutable

- **ID:** SPEC-0006
- **Módulos:** Cuentas y Transacciones
- **Estado:** Borrador
- **Fecha:** 2026-11-29
- **Issue:** #26

---

## 1. Propósito y Alcance

Definir la persistencia PostgreSQL de socios, cuentas, movimientos, transferencias e idempotencia. Cada
microservicio es dueño de su esquema (`cuentas_bc` o `transacciones_bc`). El saldo disponible nunca puede
ser negativo y los movimientos y transferencias confirmados son append-only. La lógica de transferencias
en C# queda fuera de esta especificación.

## 2. Reglas de Negocio

- **RN-026.1:** `cuentas_bc.cuentas.saldo_disponible` no puede ser menor que cero.
- **RN-026.2:** Todo saldo inicial se representa mediante un movimiento de crédito de apertura.
- **RN-026.3:** Los movimientos y transferencias son append-only; PostgreSQL rechaza `UPDATE`, `DELETE` y `TRUNCATE`.
- **RN-026.4:** Una transferencia referencia cuentas por número, sin claves foráneas entre esquemas.
- **RN-026.5:** El origen y destino de una transferencia deben ser diferentes.
- **RN-026.6:** Una clave de idempotencia identifica una sola transferencia y conserva la respuesta original.
- **RN-026.7:** Cuando se implemente la lógica transaccional, una transferencia interna registra el débito, crédito y
  sus dos movimientos en una única transacción de base de datos.
- **RN-026.8:** Las semillas son ficticias, idempotentes y nunca sobrescriben movimientos ya registrados.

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

## 5. Archivos y Verificación Local

- `database/schema/02-cuentas/01-cuentas-schema.sql`: socios, tipos, cuentas y movimientos.
- `database/schema/04-transacciones/01-transacciones-schema.sql`: transferencias y claves de idempotencia.
- `database/seeds/03-cuentas-demo.sql`: tres tipos de cuenta, cinco socios, ocho cuentas y ocho movimientos de apertura.

Los scripts se ejecutan en orden alfabético desde `database/docker-init/00-ejecutar-scripts.sh`. Para comprobar las
tablas y restricciones, iniciar PostgreSQL con Docker, consultar `\dt cuentas_bc.*` y `\dt transacciones_bc.*`,
intentar `UPDATE`/`DELETE` en movimientos y transferencias, y comprobar que el `CHECK` de saldo y la unicidad
de `clave_idempotencia` rechazan los datos inválidos.
