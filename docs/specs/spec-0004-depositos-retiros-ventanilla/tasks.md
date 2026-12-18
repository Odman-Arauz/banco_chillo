# Tareas de Ejecución: Registro de Depósitos y Retiros en Ventanilla

- **Especificación:** `SPEC-0004`
- **Issue:** #4 · #47
- **Estado:** Implementación completada en `feat/47-depositos-retiros` (pendiente de revisión y merge a `develop`)

---

## Fase 0 — Revisión documental y decisiones

- [x] **T0.1:** Consultar `RN-001.2` sobre retiros y `RN-001.3` sobre depósitos.
- [x] **T0.2:** Consultar la guía de desarrollo y las plantillas oficiales de especificación.
- [x] **T0.3:** Redactar la especificación funcional inicial con escenarios Gherkin.
- [x] **T0.4:** Documentar el plan, las tareas, riesgos y estrategia de pruebas.
- [x] **T0.5:** Revisar el umbral: confirmar formalmente que todo retiro con monto `>= USD 2,000.00` requiere autorización.
- [x] **T0.6:** Definir con Seguridad el mecanismo de autorización digital del supervisor; no aceptar ni almacenar PIN en texto claro.
- [x] **T0.7:** Definir con Cumplimiento los datos y la evidencia de origen lícito requeridos para depósitos superiores a USD 5,000.00.
- [x] **T0.8:** Aprobar el contrato de errores HTTP y la estrategia de consistencia entre microservicios.
- [x] **T0.9:** Revisar modelos, API y persistencia existentes antes de decidir los archivos finales de implementación.

## Fase 1 — Dominio

- [x] **T1.1:** Definir o reutilizar el modelo de sesión de caja y estados, evitando estados duplicados.
- [x] **T1.2:** Definir entidad/registro append-only para movimientos de ventanilla.
- [x] **T1.3:** Modelar tipo de movimiento, monto, cuenta, sesión, fecha, comprobante y referencia de transacción.
- [x] **T1.4:** Implementar validación de monto positivo y precisión monetaria acordada.
- [x] **T1.5:** Implementar la regla del umbral de supervisor para retiros iguales o superiores a USD 2,000.00.
- [x] **T1.6:** Implementar validación de saldo físico de gaveta y actualización consistente de ingreso/egreso.
- [x] **T1.7:** Definir errores de dominio para caja cerrada, identidad no válida, autorización ausente y saldos insuficientes.

## Fase 2 — Casos de uso y contratos

- [x] **T2.1:** Definir command de registro de depósito con sesión, cuenta, monto, concepto e idempotencia.
- [x] **T2.2:** Definir command de retiro con sesión, cuenta, monto, identidad e información verificable de autorización.
- [x] **T2.3:** Definir interfaces para repositorio de caja, registro de movimiento, servicio transaccional y autorización.
- [x] **T2.4:** Validar estado `ABIERTA` antes de invocar efectos en cuenta.
- [x] **T2.5:** Validar datos UAFE antes de acreditar depósitos sobre USD 5,000.00.
- [x] **T2.6:** Validar identidad, saldo disponible y efectivo de gaveta para retiros.
- [x] **T2.7:** Asegurar que monto >= USD 2,000.00 no se procese sin autorización de supervisor confirmada.
- [x] **T2.8:** Emitir comprobante único solo para operación confirmada.
- [x] **T2.9:** Implementar idempotencia y comportamiento seguro de reintentos.
- [x] **T2.10:** Definir tratamiento de timeouts y estados de resultado incierto.

## Fase 3 — Persistencia e integración

- [x] **T3.1:** Implementar repositorios para sesiones y movimientos sin permitir edición/borrado financiero.
- [x] **T3.2:** Implementar el adaptador de integración con el servicio de Cuentas (`ClienteCuentas`).
- [x] **T3.3:** Definir correlación entre movimiento de ventanilla y transacción de cuenta (`idOperacionOrigen`).
- [x] **T3.4:** Definir y configurar estrategia de idempotencia ante fallos parciales.
- [x] **T3.5:** Agregar restricciones para unicidad de comprobante, autorización y clave idempotente.
- [x] **T3.6:** Agregar migración idempotente `database/schema/03-cajeros/06-autorizaciones-retiro.sql`.
- [x] **T3.7:** Configurar timeout (5 s), telemetría segura y manejo de indisponibilidad (`503`) sin exponer secretos.

## Fase 4 — API y seguridad

- [x] **T4.1:** Exponer `POST /api/v1/cajeros/operaciones/deposito`.
- [x] **T4.2:** Exponer `POST /api/v1/cajeros/operaciones/retiro` y `POST /api/v1/cajeros/operaciones/autorizaciones`.
- [x] **T4.3:** Restringir operaciones al rol autenticado `ROLE_CAJERO` y autorizaciones a `ROLE_SUPERVISOR_CAJA`.
- [x] **T4.4:** Validar que el cajero tenga acceso a la sesión de caja indicada.
- [x] **T4.5:** Mapear errores a HTTP; la falta de autorización del supervisor responde 403 según el issue.
- [x] **T4.6:** Documentar DTOs, respuestas, idempotencia y códigos de error en OpenAPI.
- [x] **T4.7:** Enmascarar datos de cuenta e identidad en respuesta, trazas y logs.

## Fase 5 — Pruebas y verificación

- [x] **T5.1:** Agregar pruebas unitarias para el dominio y los límites monetarios.
- [x] **T5.2:** Probar retiro de USD 500.00 con saldo y gaveta suficientes.
- [x] **T5.3:** Probar retiro de USD 2,000.00 y superiores sin autorización (rechazo) y con autorización válida.
- [x] **T5.4:** Probar retiro con saldo de cuenta insuficiente y con saldo de gaveta insuficiente.
- [x] **T5.5:** Probar depósito normal y depósito superior a USD 5,000.00 sin declaración.
- [x] **T5.6:** Probar caja cerrada y ausencia de cambios en cuenta/gaveta.
- [x] **T5.7:** Probar llamadas repetidas, idempotencia, timeout y recuperación de estado incierto.
- [x] **T5.8:** Probar autorización API: usuario no autenticado, rol incorrecto y cajero autorizado.
- [x] **T5.9:** Verificar que no se registren PINes, secretos ni datos reales en logs o tests.
- [x] **T5.10:** Ejecutar `dotnet test`, build y análisis de secretos.

## Fase 6 — Revisión y entrega

- [ ] **T6.1:** Completar revisión funcional, técnica, de seguridad y de cumplimiento en PR.
- [ ] **T6.2:** Confirmar que documentación, API y comportamiento no contradicen `RN-001` ni ADRs aplicables.
- [ ] **T6.3:** Abrir/actualizar PR a `develop` con resumen, pruebas ejecutadas y riesgos conocidos.
- [ ] **T6.4:** Incluir `Closes #47` en el PR y mantener `Closes #4` para el cierre completo de la épica.
- [ ] **T6.5:** Cerrar la historia después de integrar el cambio en `develop`.

---

## Evidencia de avance

Implementación y pruebas unitarias/HTTP completadas en `feat/47-depositos-retiros`. La validación final contra PostgreSQL y el flujo completo en Docker/PR se documentan en el Pull Request correspondiente.
