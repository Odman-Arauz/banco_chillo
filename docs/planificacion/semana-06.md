# Semana 6 — hasta el domingo 20 de diciembre de 2026

**Tema:** microservicios: qué son, protocolos y frameworks (5.1 a 5.3). **Práctico:** Parte 6, crear (POST).

**Objetivo de la semana:** que el dinero se mueva por primera vez. Un cajero inicia sesión, abre su caja, registra un depósito
y un retiro, y cierra la caja cuadrada.

Milestone: **Semana 6**. Etiqueta: `semana-6`.

## Asignación

| Estudiante | Issue | Necesita antes |
|---|---|---|
| @Odman-Arauz | #44 Segundo factor, renovación de token y cierre de sesión | — |
| @Ronaldtipan | #45 Mensajería con RabbitMQ y Outbox, CI de los scripts SQL | — |
| @jostin1224jp | #46 Asignación de ventanilla y apertura de caja | #20, #21 |
| @josuebj72-ai | #47 Depósitos y retiros | #46, #49 |
| @MateoPupiales37 | #48 Arqueo y cierre de caja | #24, #46, #47 |
| @MathiasAlex2005 | #49 Apertura de cuentas y movimientos | — |
| @S0yRai | #50 Login real y pantalla de apertura | #29, #44, #46 |

## Orden de trabajo

```mermaid
flowchart LR
    I20["#20 Tablas de caja"] --> I21["#21 Ventanillas"] --> I46["#46 Apertura"]
    I46 --> I47["#47 Depósitos y retiros"]
    I49["#49 Movimientos"] --> I47
    I47 --> I48["#48 Arqueo"]
    I24["#24 Tablas de arqueo"] --> I48
    I44["#44 MFA"] --> I50["#50 PWA"]
    I29["#29 Navegación"] --> I50
    I46 --> I50
```

Primero se fusionan **#20, #24 y #49**. Quien espera a otra persona avanza con un doble de prueba que cumpla el contrato de su Issue.

## Propiedad de archivos SQL nuevos

| Archivo | Dueño |
|---|---|
| `database/schema/01-auth/03-auth-mfa.sql` | Odman |
| `database/schema/02-cuentas/02-movimientos-idempotencia.sql` | Mathias |
| `database/schema/03-cajeros/05-outbox.sql` | Ronald |
| `database/schema/03-cajeros/06-autorizaciones-retiro.sql` | Josué |

Una tabla que ya está en `develop` se cambia con un **archivo nuevo** y `ALTER TABLE ... IF NOT EXISTS`. No se edita el `CREATE TABLE` original.

## Revisión cruzada

Odman → Ronald → Jostin → Josué → Mateo → Mathias → S0yRai → Odman
