# ADR-0009: Mensajería asíncrona con RabbitMQ y Outbox transaccional

- **Estado:** Propuesto
- **Fecha:** 2026-12-17
- **Autores:** Equipo de Arquitectura
- **Decisores:** Lead Architect / Tech Lead

---

## 1. Contexto y Planteamiento del Problema

Los microservicios deben notificar operaciones confirmadas sin acoplarse a la
disponibilidad de sus consumidores. Publicar directamente después de guardar
en PostgreSQL puede perder el evento si el proceso se detiene entre ambas
acciones. La auditoría también debe conservar mensajes durante una caída del
servicio consumidor y procesarlos en orden.

## 2. Opciones Consideradas

- **Llamadas HTTP síncronas:** sencillas, pero acoplan la disponibilidad del
  emisor al consumidor y no conservan eventos si el consumidor está fuera de línea.
- **Publicación directa a RabbitMQ:** desacopla los servicios, pero mantiene la
  ventana de inconsistencia entre guardar el dato y publicar el mensaje.
- **RabbitMQ con Outbox transaccional:** el servicio guarda su cambio y el evento
  en la misma transacción; un despachador publica los pendientes y el consumidor
  confirma únicamente después de persistir.

## 3. Decisión

Elegimos RabbitMQ con exchange `topic` durable y patrón Outbox transaccional.
Los eventos usan un sobre común y routing keys explícitas. Los consumidores
usan confirmación manual, deduplicación por `eventoId`, reintentos para fallos
transitorios y una cola durable de fallidos para mensajes inválidos o agotados.

## 4. Consecuencias

### Positivas

- La operación de negocio y el evento quedan persistidos de forma atómica.
- Los servicios pueden seguir operando si RabbitMQ o un consumidor no está disponible.
- Las confirmaciones y la deduplicación permiten procesar mensajes al menos una vez.

### Negativas / Trade-offs

- Se debe mantener y monitorear la tabla Outbox y la cola de fallidos por servicio.
- La entrega es al menos una vez; los consumidores deben ser idempotentes.
- La disponibilidad eventual depende de la recuperación de RabbitMQ y de sus consumidores.
