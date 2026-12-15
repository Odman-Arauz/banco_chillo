# Semana 8 — hasta el domingo 3 de enero de 2027

**Tema:** DevOps: principios, CI/CD y herramientas (6.1 a 6.3). **Práctico:** Parte 8, actualizar (PUT).

**Objetivo de la semana:** completar las actualizaciones y que un cambio aprobado llegue a internet mediante el pipeline.
La semana siguiente es la evaluación del primer parcial.

Milestone: **Semana 8**. Etiqueta: `semana-8`.

## Asignación

| Estudiante | Issue | Necesita antes |
|---|---|---|
| @Odman-Arauz | #58 Actualizar usuarios, roles y claves; protección del repositorio | #51 |
| @Ronaldtipan | #59 Pipeline completo de CI/CD | #52, #58 |
| @jostin1224jp | #60 Solicitudes de crédito y actualización de productos | #53, #56 |
| @josuebj72-ai | #61 Reverso de operaciones y partición de la bitácora | #54 |
| @MateoPupiales37 | #62 App de escritorio y Release del `.exe` | #44, #46, #47, #48 |
| @MathiasAlex2005 | #63 Estado de cuentas y pruebas con PostgreSQL real | #56 |
| @S0yRai | #64 Administración, modo sin conexión y Vercel | #21, #57, #58, #59 |

## Qué se actualiza y qué no

| Se actualiza con PUT y control de versión | Nunca se actualiza |
|---|---|
| Usuarios, socios, productos, plantillas, agencias | Movimientos, operaciones, arqueos, transferencias, bitácora |
| Si otra persona lo cambió antes → 409 | Se corrige con un **reverso** (#61) |

## Propiedad de archivos SQL nuevos

| Archivo | Dueño |
|---|---|
| `database/schema/01-auth/05-version-usuarios.sql` | Odman |
| `database/schema/02-cuentas/03-estado-cuentas.sql` | Mathias |
| `database/schema/03-cajeros/07-reversos.sql` | Josué |
| `database/schema/05-creditos/02-evaluacion.sql` | Jostin |
| `database/schema/06-auditoria/03-particionamiento.sql` | Josué |

## Publicación en `main`

Los workflows de Supabase y de despliegue se activan cuando `develop` llegue a `main`. Esa fusión la autoriza el docente.

## Revisión cruzada

Odman → Ronald → Jostin → Josué → Mateo → Mathias → S0yRai → Odman
