# Especificación: Auditoría automática y consulta de operaciones

- **ID:** SPEC-0054
- **Módulo:** Auditoría y Cajeros
- **Estado:** En Revisión
- **Fecha:** 2026-12-17
- **Issue:** #54

---

## 1. Propósito y Alcance

Consumir eventos durables de RabbitMQ, registrar cada evento una sola vez en la cadena inmutable de auditoría y permitir consultar el detalle por identificador. Los depósitos y retiros de ventanilla deben publicar eventos mediante una misma transacción con el registro de negocio.

Incluye consultas de operaciones de Cajeros y comprobantes enmascarados. No incluye reversos ni particionamiento.

---

## 2. Historias de Usuario Asociadas

- Como auditor, quiero consultar un registro por identificador y verificar su antes/después.
- Como cajero, quiero consultar solo mis operaciones.
- Como supervisor o Administración, quiero consultar operaciones de ventanilla.
- Como operador autorizado, quiero obtener comprobantes sin exposición de datos sensibles.

---

## 3. Reglas de Negocio Aplicables

- La cola `auditoria.eventos` es durable y se enlaza al exchange `banco_chillo.eventos` con la clave `#`.
- El consumidor usa `prefetch = 1`, confirmación manual y un scope por mensaje.
- Un `eventoId` repetido se confirma sin insertar duplicados.
- Las claves desconocidas y los mensajes inválidos pasan a `auditoria.eventos.fallidos`.
- La base transitoria se reintenta; cinco intentos invalidan el mensaje.
- El POST temporal `/api/v1/auditoria/registros` queda eliminado.
- Las cuentas se muestran como `******0001` y nunca se exponen cédulas completas.

---

## 4. Criterios de Aceptación (Gherkin)

```gherkin
Escenario: Auditoría automática
  Cuando un cajero registra un depósito
  Entonces RabbitMQ entrega el evento
  Y la bitácora contiene un registro DEPOSITO

Escenario: Evento repetido
  Dado un evento ya registrado
  Cuando RabbitMQ lo entrega nuevamente
  Entonces el consumidor confirma el mensaje
  Y no crea un segundo registro

Escenario: Cajero consulta operaciones
  Dado un cajero autenticado
  Cuando consulta operaciones ajenas
  Entonces solo recibe operaciones de su propia identidad

Escenario: Comprobante enmascarado
  Dado una operación existente
  Cuando se consulta su comprobante
  Entonces la cuenta termina en sus últimos cuatro dígitos
  Y no aparece la cédula completa
```

---

## 5. Diseño Técnico y Endpoints

- `GET /api/v1/auditoria/consultas/{id}`: `ROLE_SUPERADMIN` o `ROLE_AUDITOR`; 200 o 404.
- `GET /api/v1/cajeros/operaciones`: cajero solo propio, supervisor y Administración; filtros y paginación.
- `GET /api/v1/cajeros/operaciones/{id}/comprobante`: dueño, supervisor o Administración; 200, 403 o 404.
- El mapeo de routing keys se define en el consumidor.
