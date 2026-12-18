# Plan de Implementación: Transferencias internas idempotentes y estado de cuenta

- **Especificación:** SPEC-0056
- **Issue:** #56

---

## 1. Arquitectura y Archivos Afectados

### Cuentas

- `src/services/cuentas/BancoChillo.Cuentas.Domain/Cuentas/`:
  contrato del repositorio y resultado de transferencia.
- `src/services/cuentas/BancoChillo.Cuentas.Domain/Socios/Socio.cs`:
  método de enlace al usuario autenticado.
- `src/services/cuentas/BancoChillo.Cuentas.Application/Cuentas/`:
  comando de transferencia atómica, consultas de cuentas propias y movimientos paginados.
- `src/services/cuentas/BancoChillo.Cuentas.Application/Socios/`:
  comando para enlazar socio y usuario.
- `src/services/cuentas/BancoChillo.Cuentas.Infrastructure/Persistencia/`:
  bloqueo ordenado, persistencia de movimientos y consultas con filtros.
- `src/services/cuentas/BancoChillo.Cuentas.Api/Controllers/`:
  rutas y autorización declaradas en SPEC-0056.
- `src/services/cuentas/tests/BancoChillo.Cuentas.Tests/`:
  dominio y handlers, incluyendo aislamiento y reintentos.

### Transacciones

- `src/services/transacciones/BancoChillo.Transacciones.Domain/`:
  transferencia inmutable con estado final y evento Outbox.
- `src/services/transacciones/BancoChillo.Transacciones.Application/`:
  comando, consultas, validadores, interfaces de repositorio y cliente de Cuentas.
- `src/services/transacciones/BancoChillo.Transacciones.Infrastructure/`:
  DbContext, mapeos EF, persistencia transaccional, cliente HTTP y registro DI.
- `src/services/transacciones/BancoChillo.Transacciones.Api/`:
  controlador, autorización, registro de capas y endpoints.
- `src/services/transacciones/tests/BancoChillo.Transacciones.Tests/`:
  pruebas de dominio, idempotencia, autorización, respuestas 503 y consultas.

### Base de datos y flujo de prueba

- `database/schema/04-transacciones/02-outbox.sql`: esquema append-only e idempotente para Outbox.
- `docs/postman/BancoChillo.postman_collection.json`: vínculo del usuario demo y pruebas de Cuentas y Transacciones.
- `docs/postman/README.md`: describir el nuevo flujo ejecutable.

No se modifican BuildingBlocks ni los archivos preexistentes de `spec-0006-transferencias-spi`.

## 2. Orden de Implementación

1. Acordar contratos en Domain/Application y actualizar el cliente HTTP de Cuentas sin acoplar los handlers a HTTP.
2. Implementar la transferencia de Cuentas con bloqueo determinista de ambas cuentas y doble movimiento atómico.
3. Implementar consultas protegidas y enlace explícito socio-usuario en Cuentas.
4. Implementar dominio, persistencia, idempotencia, autorización y Outbox en Transacciones.
5. Agregar la colección Postman con pruebas y datos exclusivamente ficticios.
6. Ejecutar pruebas enfocadas, build y pruebas disponibles; verificar SQL contra PostgreSQL si el entorno lo permite.

## 3. Estrategia de Pruebas

- Pruebas unitarias de Cuentas: débito/crédito, idempotencia, cuenta distinta, monto y saldo insuficiente.
- Pruebas de consultas Cuentas: socio no enlazado, propiedad, filtros de fecha/tipo y paginación.
- Pruebas de aplicación Transacciones: mismo hash, hash distinto, cuenta ajena, saldo insuficiente, falla HTTP y Outbox.
- Pruebas de API para permisos y códigos HTTP.
- Prueba PostgreSQL: dos cuentas bloqueadas en orden determinista, saldos y movimientos en una sola transacción.
- Verificación de scripts idempotentes ejecutados dos veces y flujo Gateway/Postman si Docker está disponible.

## 4. Dependencias y Restricciones

- #49 provee el dominio de movimientos idempotentes y la base de Cuentas.
- #52 proveerá el cliente HTTP resiliente y correlación. Este cambio no modifica BuildingBlocks; la dependencia queda
  aislada en `IClienteCuentas` para permitir integración sin cambiar handlers.
- No se consultan tablas de otros esquemas; el vínculo socio-usuario se realiza mediante endpoint autenticado.
- No se agregan paquetes nuevos ni datos personales reales.
