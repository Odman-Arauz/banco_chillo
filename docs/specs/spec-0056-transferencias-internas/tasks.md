# Tareas de Ejecución: Transferencias internas idempotentes y estado de cuenta

- **Especificación:** SPEC-0056
- **Issue:** #56

---

## Tareas

- [x] **T1:** Implementar transferencia atómica en Cuentas con bloqueo ordenado e idempotencia.
- [x] **T2:** Implementar `/cuentas/mias`, consulta paginada de movimientos y autorización por titular.
- [x] **T3:** Implementar el vínculo `socio.usuario_id` con validación de duplicados.
- [x] **T4:** Agregar `socioUsuarioId` a la respuesta de movimientos de Cuentas.
- [x] **T5:** Implementar dominio y validación de transferencias con estado final.
- [x] **T6:** Implementar persistencia de transferencia, hash idempotente y respuesta original en Transacciones.
- [x] **T7:** Implementar el cliente de Cuentas y mapear fallas de red a HTTP 503 sin guardar resultados.
- [x] **T8:** Implementar POST/GET de transferencias, autorización y paginación.
- [x] **T9:** Crear tabla Outbox idempotente y guardar evento con ambas identidades en la transacción local.
- [x] **T10:** Actualizar Postman con enlace del usuario demo y escenarios de transferencia e historial.
- [x] **T11:** Agregar pruebas unitarias/API y ejecutar build y suites enfocadas.
- [ ] **T12:** Probar SQL y flujo por Gateway cuando PostgreSQL y Docker estén disponibles; documentar limitaciones.

**Limitación de validación:** T12 queda pendiente porque Docker no está disponible en el entorno actual; no se ejecutó el SQL contra PostgreSQL ni el flujo por Gateway.
