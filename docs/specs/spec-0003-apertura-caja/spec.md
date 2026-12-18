# Especificación: Asignación de Ventanilla y Apertura de Caja

- **ID:** SPEC-0003
- **Módulo:** Cajeros
- **Estado:** En revisión
- **Fecha:** 2026-12-17
- **Issues relacionados:** [#20 esquema](https://github.com/Odman-Arauz/banco_chillo/issues/20), [#21 ventanillas](https://github.com/Odman-Arauz/banco_chillo/issues/21), [#46 apertura](https://github.com/Odman-Arauz/banco_chillo/issues/46)
- **Reglas:** `RN-001.1`, `ADR-0003`, `ADR-0007`

---

## 1. Propósito y alcance

Permitir asignar una ventanilla disponible a un cajero y abrir una sesión de caja con el desglose del fondo inicial por denominación. El cajero se identifica exclusivamente por el claim `sub` del JWT. El saldo inicial se calcula en el dominio a partir del catálogo activo y las cantidades recibidas; nunca se acepta un saldo total del cliente.

La operación de apertura persiste la sesión, sus líneas inmutables de denominación y el cambio de la ventanilla a `OCUPADA` en una única llamada a `SaveChangesAsync`. Depósitos/retiros, cierre de jornada y publicación de eventos quedan fuera de este alcance.

## 2. Reglas de negocio

- Un cajero solo puede tener una asignación vigente; una ventanilla solo puede tener una asignación vigente.
- Ambas reglas de unicidad se refuerzan con índices únicos parciales sobre las asignaciones cuyo `vigente_hasta` es `NULL`.
- Solo una ventanilla `DISPONIBLE` puede asignarse. La asignación registra al usuario administrativo/supervisor que la realizó y su fecha de vigencia.
- La apertura requiere que el cajero autenticado tenga asignada la ventanilla solicitada y no tenga otra sesión `ABIERTA`.
- La ventanilla debe estar `DISPONIBLE`; al abrir la caja cambia a `OCUPADA` dentro de la misma persistencia que la sesión y el desglose.
- El saldo inicial es la suma decimal exacta de `denominacion.valor * cantidad`, debe ser mayor que cero y no se redondea con punto flotante.
- Solo se aceptan denominaciones activas del catálogo. Cantidades entre 0 y 10 000, sin IDs repetidos y con al menos una cantidad positiva.
- `apertura_denominaciones.subtotal` lo genera PostgreSQL. Las líneas son append-only; la aplicación no ofrece modificación ni eliminación.
- Una caja abierta por cajero o ventanilla produce `409`. Falta de asignación o estado no válido produce `422`; recursos inexistentes `404`; solicitud inválida `400`.
- Las referencias de cajero y asignador a `auth_bc.usuarios` son lógicas, sin FK entre esquemas.

## 3. Contratos HTTP

| Método | Ruta | Autorización | Resultado |
|---|---|---|---|
| `GET` | `/api/v1/cajeros/denominaciones` | Usuario autenticado | `200`, catálogo activo ordenado por valor descendente |
| `POST` | `/api/v1/cajeros/ventanillas/{id}/asignaciones` | `ROLE_ADMIN`, `ROLE_SUPERADMIN` o `ROLE_SUPERVISOR_CAJA` | `201`, `404` o `409` |
| `POST` | `/api/v1/cajeros/sesiones/apertura` | `ROLE_CAJERO` | `201`, `400`, `404`, `409` o `422` |
| `GET` | `/api/v1/cajeros/sesiones/activa` | `ROLE_CAJERO` | `200` con desglose o `404` |

El cuerpo de asignación contiene `cajeroId`. El cuerpo de apertura contiene `ventanillaId` y `desglose: [{ denominacionId, cantidad }]`; no incluye `cajeroId` ni `saldoInicial`.

## 4. Validación de apertura

- `ventanillaId > 0`.
- Cada `denominacionId > 0` y no se repite.
- `cantidad` está entre 0 y 10 000.
- La lista no está vacía y al menos una cantidad es mayor que cero.
- La consulta verifica que cada denominación exista y siga activa antes de calcular el importe.

## 5. Criterios de aceptación

```gherkin
Característica: Asignación y apertura de caja

  Escenario: Asignación vigente
    Dado que la ventanilla está DISPONIBLE y el cajero no tiene asignación vigente
    Cuando un supervisor asigna la ventanilla al cajero
    Entonces recibe HTTP 201 y se registra quién hizo la asignación

  Escenario: Rechazar una segunda asignación vigente del cajero
    Dado que el cajero ya tiene una ventanilla asignada
    Cuando se le asigna otra ventanilla
    Entonces recibe HTTP 409

  Escenario: Abrir caja y sumar billetes y monedas
    Dado un cajero autenticado con la ventanilla 1 asignada y sin caja abierta
    Cuando abre con 10 billetes de 20 y 20 monedas de 1
    Entonces recibe HTTP 201 con saldoInicial 220.00 y estado ABIERTA
    Y la ventanilla queda OCUPADA
    Y sesión, desglose y estado se guardan en una sola persistencia

  Escenario: Cálculo monetario exacto con centavos
    Dado un cajero con ventanilla asignada
    Cuando abre con 3 monedas de 0.10
    Entonces el saldo inicial es exactamente 0.30

  Escenario: Rechazar desglose de total cero
    Cuando el cajero envía cantidades todas iguales a cero
    Entonces recibe HTTP 400 y no se crea una sesión

  Escenario: Rechazar denominación repetida
    Cuando el desglose contiene dos líneas con el mismo denominacionId
    Entonces recibe HTTP 400

  Escenario: Rechazar otra sesión abierta del cajero
    Dado que el cajero ya tiene una sesión ABIERTA
    Cuando intenta abrir otra
    Entonces recibe HTTP 409

  Escenario: Rechazar una ventanilla no disponible
    Dado que la ventanilla está OCUPADA
    Cuando se intenta abrir una caja en ella
    Entonces recibe HTTP 422

  Escenario: Rechazar ventanilla no asignada al cajero del token
    Cuando el cajero abre una ventanilla que no tiene asignada
    Entonces recibe HTTP 422
```

## 6. Persistencia y dependencias

Las tablas `denominaciones`, `asignaciones_ventanilla`, `apertura_denominaciones`, los estados y el índice parcial por ventanilla se definen en el PR del issue #20. Este issue agrega el índice parcial complementario por cajero en `05-asignacion-cajero.sql`. El PR se apila sobre el CRUD del #21 y debe integrarse después de #20 y #21.
