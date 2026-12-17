# Plan de Implementación: Esquemas de Apertura de Caja y Créditos

- **Especificación:** SPEC-0003
- **Estimación:** 1 día de trabajo de esquema y validación

---

## 1. Archivos y alcance

- [x] `database/schema/03-cajeros/01-cajeros-schema.sql`: CHECKs de estados/tipo/rango e índices únicos parciales para sesiones abiertas.
- [x] `database/schema/03-cajeros/02-ventanillas-apertura.sql`: catálogo USD, asignaciones y detalle append-only del fondo inicial.
- [x] `database/schema/05-creditos/01-creditos-schema.sql`: productos y solicitudes con FK local y referencia lógica al socio.
- [x] `database/seeds/01-catalogos-financieros.sql`: catálogos de demostración repetibles.
- [x] `docs/specs/spec-0003-apertura-caja/`: especificación, plan y checklist.

No se modifica el servicio .NET, el esquema de otros microservicios ni el archivo de operaciones de ventanilla.

## 2. Estrategia de pruebas

- Ejecutar la inicialización de esquemas y semillas en una base PostgreSQL limpia.
- Confirmar cinco ventanillas, doce denominaciones y tres productos de crédito; volver a ejecutar semillas y comprobar que las cantidades no cambian.
- Intentar insertar una segunda sesión `ABIERTA` para la misma ventanilla y para el mismo cajero; ambas operaciones deben fallar.
- Intentar insertar estados/tipos fuera de catálogo y números de ventanilla fuera de 1–50; PostgreSQL debe rechazarlos.
- Intentar `UPDATE`, `DELETE` y `TRUNCATE` en `apertura_denominaciones`; todas las operaciones deben fallar.
- Confirmar que el subtotal generado coincide con `valor_unitario * cantidad` y que no existe FK hacia otro esquema.

## 3. Dependencias y orden

El inicializador ejecuta todos los archivos de `database/schema/` en orden alfabético y luego `database/seeds/`. Por ello, `03-cajeros` y `05-creditos` quedan creados antes de ejecutar el seed financiero.

## 4. Entrega

Rama `feat/20-esquema-apertura-creditos`, PR hacia `develop` y referencia `Closes #20`. El PR debe incluir evidencia de los escenarios SQL y aprobación del revisor asignado.
