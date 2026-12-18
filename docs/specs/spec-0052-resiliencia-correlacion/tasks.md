# Tareas de Ejecución: Comunicación HTTP resiliente e identificador de correlación

- **Especificación:** SPEC-0052

---

## Tareas

- [x] **T1:** Escribir esta spec (spec, plan y tareas).
- [x] **T2:** Identificador de correlación en el Gateway.
- [x] **T3:** Identificador de correlación en los servicios .NET, logs y ProblemDetails.
- [x] **T4:** `correlacionId` automático en los eventos del Outbox.
- [x] **T5:** Clientes HTTP resilientes y `TokenServicioHandler`.
- [x] **T6:** ADR-0009: reintentos HTTP e idempotencia.
- [x] **T7:** Pruebas (mínimo 6): 25 nuevas en Gateway.Tests y BuildingBlocks.Tests.
- [x] **T8:** Postman "90 · Flujo completo del día" (corre completa cuando se fusionen #72, #76, #78, #48 y #79).
- [ ] **T9:** Migrar `ClienteCuentas` de Cajeros (espera a #78).
- [ ] **T10:** Coordinar con Mateo el middleware de Node (#55).
- [ ] **T11:** Probar con Docker los dos escenarios del Issue y abrir el PR.
