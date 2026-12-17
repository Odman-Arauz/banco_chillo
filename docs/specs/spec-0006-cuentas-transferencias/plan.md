# Plan de implementación — Issue #49

## Alcance

Implementar el único punto que cambia los saldos en el microservicio Cuentas: apertura con saldo cero, consulta de
cuenta con titular y registro atómico/idempotente de créditos y débitos. No se implementan transferencias ni estados
de cuenta.

## Archivos

### Especificación y base de datos

- `docs/specs/spec-0006-cuentas-transferencias/spec.md`: contrato HTTP, reglas, respuestas y escenarios de aceptación.
- `database/schema/02-cuentas/02-movimientos-idempotencia.sql`: índice único parcial sobre cuenta/operación/tipo y
  secuencia de números de cuenta, idempotente al ejecutarse repetidamente.

### Domain — `src/services/cuentas/BancoChillo.Cuentas.Domain`

- `Cuentas/Cuenta.cs`: apertura en cero, crédito, débito, estado y versión de concurrencia.
- `Cuentas/Movimiento.cs`: registro inmutable con saldo resultante.
- `Cuentas/Socio.cs` y `Cuentas/TipoCuenta.cs`: datos de referencia del esquema `cuentas_bc`.
- `Cuentas/IARepositorioCuentas.cs`: contratos de lectura y persistencia requeridos por Application.
- `Cuentas/TipoMovimiento.cs`, `Cuentas/OrigenMovimiento.cs` y resultado de persistencia: valores del dominio.

### Application — `src/services/cuentas/BancoChillo.Cuentas.Application`

- Handlers, comandos/consultas, validadores y DTOs para abrir una cuenta, obtenerla y registrar movimientos.
- `DependencyInjection.cs`: registro de MediatR, FluentValidation y comportamiento de validación.
- El handler de movimiento devuelve el movimiento previo en reintentos idénticos y reintenta hasta tres veces ante
  conflictos optimistas.

### Infrastructure — `src/services/cuentas/BancoChillo.Cuentas.Infrastructure`

- DbContext y mapeos EF Core para las tablas propias de `cuentas_bc`.
- Repositorio EF Core: lectura de socio/tipo/cuenta, asignación de número, bloqueo de la fila durante el movimiento,
  guardado de cuenta y movimiento en un solo `SaveChangesAsync`, y clasificación explícita de conflictos de
  concurrencia e idempotencia.
- Registro de DbContext, repositorio y health check en `DependencyInjection.cs`.

### Api — `src/services/cuentas/BancoChillo.Cuentas.Api`

- Registrar Application e Infrastructure en `Program.cs`.
- Controlador `/api/v1/cuentas`: POST protegido por administración/cajero, GET de cuenta con titular y POST de
  movimiento protegido exclusivamente por `ROLE_SERVICIO`.
- Agregar `RolesBancarios.Servicio` al building block compartido de seguridad.

### Pruebas — `src/services/cuentas/tests/BancoChillo.Cuentas.Tests`

- Pruebas de dominio para apertura, crédito, débito, saldo insuficiente, estado bloqueado y precisión monetaria.
- Pruebas de aplicación para idempotencia, conflicto por monto distinto y reintentos por concurrencia.
- Validación manual documentada en el PR: PostgreSQL/Docker, permisos, repetición del SQL y diez débitos concurrentes.

## Verificación

- `dotnet test src/services/cuentas/tests/BancoChillo.Cuentas.Tests`
- `dotnet build src/services/cuentas/BancoChillo.Cuentas.Api`
- `dotnet test`
- Ejecutar dos veces `database/schema/02-cuentas/02-movimientos-idempotencia.sql`.
- Contra PostgreSQL: diez débitos simultáneos de 100.00 sobre 500.00 deben producir cinco éxitos y saldo 0.00.
