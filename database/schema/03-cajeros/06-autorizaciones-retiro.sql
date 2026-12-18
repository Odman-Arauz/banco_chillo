-- ===================================================
-- Esquema 03: Autorizaciones de Retiro y Comprobantes
-- Issue #47 · SPEC-0004 · ADR-0003 · ADR-0007
-- Tabla append-only: sin UPDATE ni DELETE sobre autorizaciones.
-- ===================================================

CREATE SCHEMA IF NOT EXISTS cajeros_bc;

CREATE TABLE IF NOT EXISTS cajeros_bc.autorizaciones_retiro (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    sesion_caja_id UUID NOT NULL REFERENCES cajeros_bc.sesiones_caja(id),
    numero_cuenta VARCHAR(20) NOT NULL,
    monto NUMERIC(14, 2) NOT NULL CHECK (monto > 0),
    supervisor_id UUID NOT NULL, -- Referencia lógica a auth_bc.usuarios
    creado_en TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    expira_en TIMESTAMP WITH TIME ZONE NOT NULL,
    CONSTRAINT chk_autorizaciones_expiracion CHECK (expira_en > creado_en)
);

CREATE INDEX IF NOT EXISTS idx_autorizaciones_retiro_sesion_cuenta
    ON cajeros_bc.autorizaciones_retiro (sesion_caja_id, numero_cuenta, expira_en DESC);

CREATE OR REPLACE FUNCTION cajeros_bc.impedir_modificacion_autorizaciones()
RETURNS TRIGGER AS $$
BEGIN
    RAISE EXCEPTION 'La tabla %.% es inmutable (append-only): no se permite %',
        TG_TABLE_SCHEMA, TG_TABLE_NAME, TG_OP;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_autorizaciones_retiro_inmutables ON cajeros_bc.autorizaciones_retiro;
CREATE TRIGGER trg_autorizaciones_retiro_inmutables
    BEFORE UPDATE OR DELETE ON cajeros_bc.autorizaciones_retiro
    FOR EACH ROW EXECUTE FUNCTION cajeros_bc.impedir_modificacion_autorizaciones();

ALTER TABLE cajeros_bc.operaciones_ventanilla
    ADD COLUMN IF NOT EXISTS autorizacion_id UUID UNIQUE REFERENCES cajeros_bc.autorizaciones_retiro(id),
    ADD COLUMN IF NOT EXISTS numero_comprobante VARCHAR(30) UNIQUE,
    ADD COLUMN IF NOT EXISTS declaracion_fondos JSONB;
