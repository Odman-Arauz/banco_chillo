# Especificación: Esquemas de Ventanillas, Apertura de Caja y Créditos

- **ID:** SPEC-0003
- **Módulo:** Cajeros / Créditos
- **Estado:** En revisión
- **Fecha:** 2026-12-17
- **Issue asociado:** [#20](https://github.com/Odman-Arauz/banco_chillo/issues/20)
- **Épicas relacionadas:** [#3 apertura de caja](https://github.com/Odman-Arauz/banco_chillo/issues/3) y [#8 créditos](https://github.com/Odman-Arauz/banco_chillo/issues/8)
- **Reglas y decisiones relacionadas:** `RN-001.1`, `ADR-0003` y `ADR-0007`

---

## 1. Propósito y alcance

Definir la persistencia PostgreSQL necesaria para el catálogo de ventanillas, la asignación de cajeros, la apertura de caja con desglose de efectivo y el catálogo/solicitudes de crédito. Esta entrega comprende esquemas, restricciones, índices, semillas ficticias e idempotentes y su diagrama ER.

El alcance no implementa endpoints .NET, cálculos de amortización, apertura de caja desde la API ni el arqueo de cierre. El arqueo se documenta por separado en `SPEC-0005` y no debe depender de una tabla que permita borrar el desglose en cascada.

## 2. Historias de usuario asociadas

- **US-01 — Ventanilla:** Como administrador de agencia, quiero que cada ventanilla tenga número, tipo y estado válidos para mantener un catálogo consistente.
- **US-02 — Apertura:** Como cajero, quiero asociar una sesión abierta a mi ventanilla y conservar el desglose del fondo inicial para iniciar la jornada con trazabilidad.
- **US-03 — Crédito:** Como responsable del módulo de créditos, quiero registrar productos y solicitudes con montos, plazos y sistemas de amortización validados.

## 3. Reglas de negocio aplicables

- Un cajero y una ventanilla pueden tener como máximo una sesión en estado `ABIERTA` al mismo tiempo (`RN-001.1`).
- El número de ventanilla está entre 1 y 50; es único por agencia. Tipo y estado deben pertenecer a sus catálogos permitidos.
- El desglose de apertura conserva el valor unitario, cantidad y subtotal calculado. Los registros no se actualizan, eliminan ni truncan (`ADR-0003`).
- Las tablas pertenecen a `cajeros_bc` o `creditos_bc`; no hay claves foráneas entre esquemas (`ADR-0007`). `socio_id` y los identificadores de usuarios son referencias lógicas.
- Los datos de semilla son ficticios y los `INSERT` se pueden ejecutar más de una vez sin duplicar registros.

## 4. Criterios de aceptación (Gherkin)

```gherkin
Característica: Esquemas de ventanillas, apertura y créditos

  Escenario: Rechazar número de ventanilla fuera del rango
    Dado que existe una agencia
    Cuando se intenta guardar una ventanilla con número 51
    Entonces PostgreSQL rechaza el registro por una restricción CHECK

  Escenario: Evitar sesiones abiertas duplicadas por ventanilla
    Dado que una ventanilla ya tiene una sesión en estado ABIERTA
    Cuando se inserta otra sesión ABIERTA para esa ventanilla
    Entonces PostgreSQL rechaza el registro por el índice único parcial

  Escenario: Evitar sesiones abiertas duplicadas por cajero
    Dado que un cajero ya tiene una sesión en estado ABIERTA
    Cuando se inserta otra sesión ABIERTA para ese cajero
    Entonces PostgreSQL rechaza el registro por el índice único parcial

  Escenario: Conservar inmutable el desglose de apertura
    Dado que existe una línea en apertura_denominaciones
    Cuando se intenta actualizar, eliminar o truncar esa tabla
    Entonces PostgreSQL rechaza la operación

  Escenario: Calcular el subtotal de una denominación
    Dado que el valor unitario es 10.00 y la cantidad es 5
    Cuando se inserta el desglose de apertura
    Entonces el subtotal generado es 50.00

  Escenario: Mantener repetibles las semillas
    Dado que los catálogos y productos de ejemplo ya fueron insertados
    Cuando se ejecutan de nuevo las semillas financieras
    Entonces no se duplican denominaciones, ventanillas ni productos
```

## 5. Diseño técnico

### Archivos SQL

- `database/schema/03-cajeros/01-cajeros-schema.sql`: restricciones de agencia, ventanilla y sesión; índices parciales de sesión abierta.
- `database/schema/03-cajeros/02-ventanillas-apertura.sql`: denominaciones, asignaciones y desglose inmutable de apertura.
- `database/schema/05-creditos/01-creditos-schema.sql`: productos y solicitudes de crédito.
- `database/seeds/01-catalogos-financieros.sql`: denominaciones USD, cinco ventanillas y tres productos de ejemplo.

### Diagrama ER

```mermaid
erDiagram
    AGENCIAS ||--o{ VENTANILLAS : contiene
    VENTANILLAS ||--o{ SESIONES_CAJA : registra
    VENTANILLAS ||--o{ ASIGNACIONES_VENTANILLA : asigna
    SESIONES_CAJA ||--o{ APERTURA_DENOMINACIONES : desglosa
    DENOMINACIONES ||--o{ APERTURA_DENOMINACIONES : identifica
    PRODUCTOS_CREDITO ||--o{ SOLICITUDES_CREDITO : clasifica

    AGENCIAS {
        int id PK
        string codigo UK
        string estado
    }
    VENTANILLAS {
        int id PK
        int agencia_id FK
        int numero_ventanilla
        string tipo
        string estado
    }
    SESIONES_CAJA {
        uuid id PK
        int ventanilla_id FK
        uuid cajero_id
        decimal saldo_inicial
        string estado
    }
    DENOMINACIONES {
        int id PK
        string tipo
        decimal valor
        boolean activa
    }
    ASIGNACIONES_VENTANILLA {
        uuid id PK
        int ventanilla_id FK
        uuid cajero_id
        timestamptz vigente_desde
        timestamptz vigente_hasta
        uuid asignado_por
    }
    APERTURA_DENOMINACIONES {
        bigint id PK
        uuid sesion_caja_id FK
        int denominacion_id FK
        decimal valor_unitario
        int cantidad
        decimal subtotal
    }
    PRODUCTOS_CREDITO {
        int id PK
        string codigo UK
        decimal tasa_anual
        decimal monto_minimo
        decimal monto_maximo
    }
    SOLICITUDES_CREDITO {
        uuid id PK
        uuid socio_id
        int producto_id FK
        decimal monto
        int plazo_meses
        string sistema_amortizacion
        string estado
    }
```

No se define endpoint en este Issue: la apertura de caja desde la API y el CRUD de ventanillas corresponden a entregas posteriores.
