# Plan de Implementación: Asignación y Apertura de Caja

- **Especificación:** SPEC-0003
- **Issue:** [#46](https://github.com/Odman-Arauz/banco_chillo/issues/46)

---

## Archivos

- Domain: `Denominacion`, `AsignacionVentanilla`, `SesionCaja`, `AperturaDenominacion` y transiciones `Ocupar`/`Liberar` de `Ventanilla`.
- Application: listado de denominaciones, asignación, apertura y consulta de sesión activa, con validadores y DTOs.
- Infrastructure: mapeos EF, DbSets, repositorio de flujo de caja y registro DI.
- SQL: índice único parcial por `cajero_id` para proteger asignaciones vigentes concurrentes.
- Script incremental: `database/schema/03-cajeros/05-asignacion-cajero.sql`, ejecutado después de los esquemas #20/#22.
- API: catálogo, asignación, apertura y consulta activa con autorización y claim `sub`.
- Tests: reglas de dominio y casos de uso con repositorios en memoria.

No se modifican los archivos SQL de los issues #20/#22 ni los servicios de otros microservicios.

## Persistencia atómica

La apertura agrega sesión y líneas del desglose, cambia `ventanillas.estado` y ejecuta un solo `SaveChangesAsync`. El subtotal se mapea como generado por la base de datos. Una violación `23505` de los índices únicos parciales se traduce a `ExcepcionConflicto`.

## Validación

- `dotnet build src/services/cajeros/BancoChillo.Cajeros.Api/BancoChillo.Cajeros.Api.csproj`
- `dotnet test src/services/cajeros/tests/BancoChillo.Cajeros.Tests/BancoChillo.Cajeros.Tests.csproj`
- Pruebas SQL en PostgreSQL cuando Docker esté disponible; verificar dos aperturas simultáneas, inmutabilidad y estado persistido de ventanilla.
