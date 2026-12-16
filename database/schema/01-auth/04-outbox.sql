-- ===================================================
-- Esquema 01 (Ampliación S7): Outbox de eventos de Auth
-- Issue #51 · SPEC-0001 · ADR-0007
-- Tabla compatible con el contrato de outbox_mensajes (#45) y RLS habilitado.
-- ===================================================

CREATE TABLE IF NOT EXISTS auth_bc.outbox_mensajes (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tipo VARCHAR(100) NOT NULL,
    contenido JSONB NOT NULL,
    creado_en TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    publicado_en TIMESTAMP WITH TIME ZONE,
    intentos INT NOT NULL DEFAULT 0,
    ultimo_error TEXT
);

CREATE INDEX IF NOT EXISTS idx_auth_outbox_pendientes
    ON auth_bc.outbox_mensajes (creado_en)
    WHERE publicado_en IS NULL;

ALTER TABLE auth_bc.outbox_mensajes ENABLE ROW LEVEL SECURITY;
