# Plan de implementación: SPEC-0054

## Archivos a modificar o crear

- `database/schema/06-auditoria/02-tipos-operacion.sql`
- `src/services/auditoria/BancoChillo.Auditoria.Domain/Registros/TipoOperacion.cs`
- `src/services/auditoria/BancoChillo.Auditoria.Infrastructure/Mensajeria/ConsumidorEventos.cs`
- `src/services/auditoria/BancoChillo.Auditoria.Infrastructure/DependencyInjection.cs`
- `src/services/auditoria/BancoChillo.Auditoria.Api/Controllers/AuditoriaController.cs`
- `src/services/auditoria/BancoChillo.Auditoria.Application/Registros/Consultas/ConsultarBitacora.cs`
- `src/services/auditoria/BancoChillo.Auditoria.Infrastructure/Persistencia/Repositorios/RegistroAuditoriaRepositorio.cs`
- `src/services/cajeros/BancoChillo.Cajeros.Application/Operaciones/**`
- `src/services/cajeros/BancoChillo.Cajeros.Domain/Operaciones/**`
- `src/services/cajeros/BancoChillo.Cajeros.Infrastructure/**`
- `src/services/cajeros/BancoChillo.Cajeros.Api/Controllers/OperacionesController.cs`
- Pruebas de ambos microservicios.

## Implementación

1. Crear una especificación aprobable antes del código.
2. Actualizar tipos SQL y C#.
3. Implementar consumidor y confirmaciones manuales.
4. Retirar el endpoint temporal de escritura.
5. Publicar depósitos y retiros por outbox local.
6. Agregar consultas y comprobantes.
7. Ejecutar build y pruebas.
