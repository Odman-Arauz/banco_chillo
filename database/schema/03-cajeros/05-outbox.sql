-- Cola transaccional de integración de Cajeros.
CREATE TABLE IF NOT EXISTS cajeros_bc.outbox_mensajes (
    id UUID PRIMARY KEY,
    tipo VARCHAR(100) NOT NULL,
    contenido JSONB NOT NULL,
    creado_en TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    publicado_en TIMESTAMP WITH TIME ZONE,
    intentos INTEGER NOT NULL DEFAULT 0,
    ultimo_error TEXT
);

CREATE INDEX IF NOT EXISTS idx_cajeros_outbox_pendientes
    ON cajeros_bc.outbox_mensajes (creado_en)
    WHERE publicado_en IS NULL;
