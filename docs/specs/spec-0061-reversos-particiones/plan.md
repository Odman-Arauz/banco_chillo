# Plan de implementación: SPEC-0061

- **Dependencia:** rama/PR de SPEC-0054; sin modificar el PR #79 ni su metadata.
- **Rama:** `feat/61-reversos-particiones`, desde `feat/54-consumidor-auditoria`.
- **Alcance:** solo Cajeros, Auditoría, sus scripts SQL y documentación de las specs afectadas.

## 1. Archivos previstos

- `database/schema/03-cajeros/07-reversos.sql`
- `database/schema/06-auditoria/03-particionamiento.sql`
- `docs/specs/spec-0061-reversos-particiones/{spec.md,plan.md,tasks.md}`
- `docs/specs/spec-0009-auditoria-inmutable/plan.md`
- Cajeros:
  - `Domain/Operaciones/OperacionVentanilla.cs` y `IOperacionVentanillaRepositorio.cs`
  - `Application/Operaciones/Comandos/ReversarOperacion.cs` y excepciones pertinentes
  - `Infrastructure/Persistencia/Repositorios/OperacionVentanillaRepositorio.cs` y configuración EF
  - `Api/Controllers/OperacionesController.cs`
  - pruebas unitarias/API de operaciones
- Auditoría:
  - `Domain/Registros/IRegistroAuditoriaRepositorio.cs`
  - `Application/Registros/Comandos/MapeadorTipoOperacion.cs`, `RegistrarEvento.cs` y `Consultas/VerificarIntegridad.cs`
  - `Infrastructure/Persistencia/Repositorios/RegistroAuditoriaRepositorio.cs`, configuración y `AuditoriaDbContext.cs`
  - pruebas de auditoría y repositorio en memoria

Se mantendrá el flujo existente de bloqueo de sesión, cliente Cuentas y Outbox. No se modificarán Gateway, otros microservicios emisores, dependencias ni configuración global.
El script `02-tipos-operacion.sql` ya admite los tres tipos de auditoría requeridos, por lo que no se modifica.

## 2. Estrategia

1. Añadir y confirmar esta especificación antes del código.
2. Implementar el reverso append-only, su endpoint, autorización, idempotencia y evento Outbox.
3. Implementar script de particionamiento transaccional e idempotente, preservando ids, datos, hashes y secuencia; mantener deduplicación con `eventos_procesados`.
4. Cambiar la verificación de integridad a páginas de hasta 1000 y mapear los tres routing keys nuevos.
5. Añadir pruebas focalizadas para reglas de reverso, deduplicación y alteración en el segundo lote; probar SQL dos veces en PostgreSQL cuando el entorno disponible lo permita.
6. Ejecutar build, pruebas y revisión de diff; mantener el PR como dependiente de la rama del Issue #54, sin stack nativo.

## 3. Informe

La Parte 8 debe explicar que PUT no aplica a operaciones ejecutadas: se preserva el asiento y sus efectos, y una corrección se contabiliza como un nuevo movimiento opuesto.
