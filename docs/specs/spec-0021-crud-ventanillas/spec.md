# Especificación: CRUD de Ventanillas

- **ID:** SPEC-0021
- **Módulo:** Cajeros
- **Estado:** En revisión
- **Fecha:** 2026-12-17
- **Issue asociado:** [#21](https://github.com/Odman-Arauz/banco_chillo/issues/21)
- **Dependencia:** [#20 esquema de ventanillas y apertura](https://github.com/Odman-Arauz/banco_chillo/issues/20)

---

## 1. Propósito y alcance

Especificar la consulta y administración de ventanillas en el microservicio Cajeros, siguiendo el CRUD de agencias como patrón del servicio. Incluye listado por agencia, consulta por ID, creación, actualización exclusiva del tipo y baja lógica.

No incluye asignación de cajeros, apertura de caja funcional ni operaciones de ventanilla. La pantalla de apertura se entrega como mockup visual, no como endpoint.

## 2. Historia de usuario

Como administrador de agencia, quiero gestionar ventanillas asociadas a agencias activas para que el personal pueda operar únicamente en puestos válidos y disponibles.

## 3. Reglas de negocio

- Una ventanilla pertenece a una agencia existente y activa. Agencia inexistente: HTTP 404. Agencia inactiva: HTTP 422.
- El número está entre 1 y 50 y es único dentro de la agencia. Un duplicado devuelve HTTP 409.
- El tipo permitido es `GENERAL`, `PREFERENCIAL` o `EMPRESARIAL`. Toda ventanilla nueva comienza en estado `DISPONIBLE`.
- La actualización solo cambia el tipo; no permite cambiar agencia, número ni estado.
- La baja es lógica (`INACTIVA`). Se rechaza con HTTP 422 si la ventanilla está `OCUPADA` o tiene una sesión de caja `ABIERTA`.
- Las lecturas requieren usuario autenticado. Crear, actualizar y desactivar requieren `RolesBancarios.Administracion`.

## 4. Contrato HTTP

| Método | Ruta | Respuesta de éxito |
|---|---|---|
| `GET` | `/api/v1/cajeros/agencias/{agenciaId}/ventanillas` | `200` y lista ordenada por número |
| `GET` | `/api/v1/cajeros/ventanillas/{id}` | `200` o `404` |
| `POST` | `/api/v1/cajeros/ventanillas` | `201` con `Location` |
| `PUT` | `/api/v1/cajeros/ventanillas/{id}` | `200`; solo actualiza `tipo` |
| `DELETE` | `/api/v1/cajeros/ventanillas/{id}` | `204`; baja lógica |

El cuerpo de creación contiene `agenciaId`, `numeroVentanilla` y `tipo`. El cuerpo de actualización contiene únicamente `tipo`. Los errores usan ProblemDetails: `400` validación, `401` autenticación, `403` rol insuficiente, `404` recurso ausente, `409` número duplicado y `422` regla de dominio.

## 5. Criterios de aceptación

```gherkin
Característica: CRUD de ventanillas

  Escenario: Crear una ventanilla válida
    Dado que AG-001 está activa y no tiene la ventanilla 1
    Cuando un administrador crea la ventanilla 1 de tipo GENERAL
    Entonces recibe HTTP 201 y el estado DISPONIBLE

  Escenario: Rechazar un número fuera del rango
    Cuando se envía el número 51
    Entonces la API responde HTTP 400 con error en NumeroVentanilla

  Escenario: Rechazar un número duplicado en la agencia
    Dado que AG-001 ya tiene la ventanilla 1
    Cuando se crea otra ventanilla 1 en AG-001
    Entonces la API responde HTTP 409

  Escenario: Agencia inexistente
    Cuando se crea una ventanilla para una agencia inexistente
    Entonces la API responde HTTP 404

  Escenario: Agencia inactiva
    Cuando se crea una ventanilla para AG-002 inactiva
    Entonces la API responde HTTP 422

  Escenario: No desactivar una ventanilla ocupada
    Dado que la ventanilla tiene una sesión de caja ABIERTA
    Cuando se solicita su baja
    Entonces la API responde HTTP 422 y la ventanilla permanece activa
```

## 6. Diseño y evidencia visual

Los endpoints siguen CQRS/MediatR y la entidad no se expone directamente. El modelo EF se limita a `cajeros_bc` y referencia `agencias` dentro del mismo esquema. Los prototipos locales de lista y apertura están en `docs/mockups/cajeros/`; el segundo es solo una vista de diseño.