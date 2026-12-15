# Semana 7 — hasta el domingo 27 de diciembre de 2026

**Tema:** comunicación entre microservicios e implementación (5.4 a 5.6). **Práctico:** Parte 7, leer (GET).

**Objetivo de la semana:** que los servicios se comuniquen. Un depósito queda auditado y avisado al socio sin que nadie lo registre a mano,
y el socio ve sus movimientos y transfiere desde la PWA.

Milestone: **Semana 7**. Etiqueta: `semana-7`.

## Asignación

| Estudiante | Issue | Necesita antes |
|---|---|---|
| @Odman-Arauz | #51 Consulta de usuarios, historial de accesos y evento de login | #44, #45 |
| @Ronaldtipan | #52 Clientes HTTP resilientes, correlación y Postman completo | #45 |
| @jostin1224jp | #53 Simulador de créditos y consulta de sesiones | #20, #46 |
| @josuebj72-ai | #54 Consumidor de auditoría y consulta de operaciones | #45, #47 |
| @MateoPupiales37 | #55 Consumidor de notificaciones (Node.js) y bandeja | #25, #45, #56 |
| @MathiasAlex2005 | #56 Transferencias internas y estado de cuenta | #49, #52 |
| @S0yRai | #57 Panel del socio, transferencias y ventanilla | #47, #48, #50, #56 |

## Cómo se comunican los servicios

```mermaid
flowchart LR
    PWA --> GW[Gateway]
    GW --> Auth & Cajeros & Cuentas & Transacciones & Creditos & Auditoria & Notificaciones
    Cajeros -- HTTP --> Cuentas
    Transacciones -- HTTP --> Cuentas
    Auth & Cajeros & Transacciones -. evento .-> MQ[(RabbitMQ)]
    MQ -.-> Auditoria & Notificaciones
```

- **HTTP** cuando se necesita la respuesta para continuar, por ejemplo saber si hay saldo.
- **Evento** cuando otro servicio solo debe enterarse. El contrato está en el Issue #45; nadie lo cambia por su cuenta.

## Propiedad de archivos SQL nuevos

| Archivo | Dueño |
|---|---|
| `database/schema/01-auth/04-outbox.sql` | Odman |
| `database/schema/04-transacciones/02-outbox.sql` | Mathias |
| `database/schema/06-auditoria/02-tipos-operacion.sql` | Josué |
| `database/schema/07-notificaciones/03-consumidor.sql` | Mateo |

## Revisión cruzada

Odman → Ronald → Jostin → Josué → Mateo → Mathias → S0yRai → Odman
