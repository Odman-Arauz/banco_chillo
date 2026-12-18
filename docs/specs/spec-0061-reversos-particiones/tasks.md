# Tareas: SPEC-0061

- [ ] Crear spec, plan y tareas antes de programar.
- [ ] Agregar columnas de enlace/motivo para reversos.
- [ ] Implementar reverso con autorización, bloqueo de sesión, llamada a Cuentas, Outbox e idempotencia.
- [ ] Exponer `POST /api/v1/cajeros/operaciones/{id}/reverso`.
- [ ] Agregar evento `cajeros.operacion.reversada` y pruebas de reversos.
- [ ] Implementar particionamiento mensual idempotente y tabla de eventos procesados.
- [ ] Mapear tipos de auditoría nuevos y verificar la cadena por lotes de 1000.
- [ ] Añadir pruebas de evento repetido y alteración en el segundo lote.
- [ ] Probar scripts SQL dos veces y validar conteo de datos cuando PostgreSQL esté disponible.
- [ ] Ejecutar build y pruebas .NET; revisar diff limitado al Issue #61.
- [ ] Subir el PR dependiente, documentar validación y explicar en Parte 8 por qué no existe PUT.
