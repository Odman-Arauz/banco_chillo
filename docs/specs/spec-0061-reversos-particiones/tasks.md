# Tareas: SPEC-0061

- [x] Crear spec, plan y tareas antes de programar.
- [x] Agregar columnas de enlace/motivo para reversos.
- [x] Implementar reverso con autorización, bloqueo de sesión, llamada a Cuentas, Outbox e idempotencia.
- [x] Exponer `POST /api/v1/cajeros/operaciones/{id}/reverso`.
- [x] Agregar evento `cajeros.operacion.reversada` y pruebas de reversos.
- [x] Implementar particionamiento mensual idempotente y tabla de eventos procesados.
- [x] Mapear tipos de auditoría nuevos y verificar la cadena por lotes de 1000.
- [x] Añadir pruebas de evento repetido y alteración en el segundo lote.
- [ ] Probar scripts SQL dos veces y validar conteo de datos: Docker/PostgreSQL local no respondió; no se modificó ni borró la base existente.
- [x] Ejecutar build y pruebas .NET; revisar diff limitado al Issue #61.
- [x] Abrir PR #81 dependiente de #79, documentar validación y explicar en Parte 8 por qué no existe PUT. CI/Gitleaks no se disparó porque la base es una rama feature y los workflows filtran a `main`/`develop`.
