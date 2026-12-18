-- ===================================================
-- Esquema 03: Outbox de eventos (Cajeros)
-- Issue #45 · ADR-0009 · ADR-0007
--
-- PLANTILLA para los demás servicios: copia este archivo a tu carpeta de database/schema/
-- y cambia solo el esquema (cajeros_bc → auth_bc, transacciones_bc, …).
--
-- Cada evento se guarda aquí en la MISMA transacción que la operación de negocio.
-- El DespachadorOutbox (BuildingBlocks.Mensajeria) lo envía a RabbitMQ y llena publicado_en.
-- A diferencia de las tablas contables, esta tabla SÍ se actualiza (publicado_en, intentos):
-- no guarda dinero, solo avisos pendientes de enviar.
-- ===================================================

CREATE SCHEMA IF NOT EXISTS cajeros_bc;

CREATE TABLE IF NOT EXISTS cajeros_bc.outbox_mensajes (
    id UUID PRIMARY KEY,                               -- = eventoId del sobre
    tipo VARCHAR(120) NOT NULL,                        -- routing key, ej. cajeros.deposito.registrado
    contenido JSONB NOT NULL,                          -- sobre completo (EventoIntegracion)
    creado_en TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT now(),
    publicado_en TIMESTAMP WITH TIME ZONE NULL,        -- NULL = pendiente de enviar
    intentos INT NOT NULL DEFAULT 0 CHECK (intentos >= 0),
    ultimo_error TEXT NULL
);

-- Índice parcial: el despachador solo busca los pendientes, en orden de llegada.
CREATE INDEX IF NOT EXISTS idx_outbox_mensajes_pendientes
    ON cajeros_bc.outbox_mensajes (creado_en)
    WHERE publicado_en IS NULL;
