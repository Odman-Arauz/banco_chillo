# Plan de Implementación: CRUD de Ventanillas

- **Especificación:** SPEC-0021
- **Estimación:** 1 día de trabajo

---

## 1. Archivos y alcance

- Dominio: `Ventanilla`, estados, tipos y contrato `IVentanillaRepositorio`.
- Aplicación: DTO, crear/actualizar/desactivar, consultas, validadores y handlers.
- Infraestructura: configuración EF, `DbSet`, repositorio y registro DI.
- API: `VentanillasController` con autorización por endpoint.
- Pruebas: tests unitarios del dominio/aplicación con repositorios en memoria.
- Evidencia: mockups HTML locales de lista de ventanillas y apertura de caja.

No se modifica el esquema SQL de #20 ni se implementan endpoints de apertura/asignación.

## 2. Estrategia de pruebas

- Compilar `BancoChillo.Cajeros.Api` y `BancoChillo.Cajeros.Infrastructure` con el SDK indicado por `global.json`.
- Ejecutar `dotnet test src/services/cajeros/tests/BancoChillo.Cajeros.Tests/BancoChillo.Cajeros.Tests.csproj`.
- Cubrir creación válida, rango, duplicado, agencia inexistente/inactiva, sesión abierta al desactivar, actualización exclusiva de tipo y baja lógica.
- Verificar rutas y políticas de autorización en el controlador.
- Validar que el repositorio consulta solo `cajeros_bc` y captura violación de unicidad para devolver conflicto.

## 3. Entrega

Rama `feat/21-crud-ventanillas`, PR hacia `develop` con `Closes #21`. Como depende del esquema de #20, el PR debe integrarse después del PR #71.