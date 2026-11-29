-- ===================================================
-- Esquema 06: Auditoría Inmutable (Bitácora de Operaciones)
-- Issue #22 · SPEC-0009 · ADR-0003 · ADR-0007
-- Nota: El particionamiento mensual queda planificado para la semana 8.
-- ===================================================

CREATE SCHEMA IF NOT EXISTS auditoria_bc;

CREATE TABLE IF NOT EXISTS auditoria_bc.bitacora_operaciones (
    id BIGSERIAL PRIMARY KEY,
    evento_id UUID UNIQUE NOT NULL,
    tipo_operacion VARCHAR(30) NOT NULL
        CHECK (tipo_operacion IN ('APERTURA_CAJA', 'DEPOSITO', 'RETIRO', 'TRANSFERENCIA', 'LOGIN')),
    usuario_id UUID NOT NULL, -- Referencia lógica a auth_bc.usuarios
    servicio_origen VARCHAR(40) NOT NULL,
    datos_antes JSONB,
    datos_despues JSONB,
    ip_origen VARCHAR(45),
    fecha_timestamp TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    hash_anterior CHAR(64),
    hash_integridad CHAR(64) NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_bitacora_operaciones_fecha
    ON auditoria_bc.bitacora_operaciones (fecha_timestamp);

CREATE INDEX IF NOT EXISTS idx_bitacora_operaciones_usuario
    ON auditoria_bc.bitacora_operaciones (usuario_id);

CREATE INDEX IF NOT EXISTS idx_bitacora_operaciones_tipo
    ON auditoria_bc.bitacora_operaciones (tipo_operacion);

-- Función y trigger append-only: ningún registro de auditoría puede alterarse o eliminarse.
CREATE OR REPLACE FUNCTION auditoria_bc.impedir_modificacion()
RETURNS TRIGGER AS $$
BEGIN
    RAISE EXCEPTION 'La tabla %.% es inmutable (append-only): no se permite %',
        TG_TABLE_SCHEMA, TG_TABLE_NAME, TG_OP;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_bitacora_operaciones_inmutable ON auditoria_bc.bitacora_operaciones;
CREATE TRIGGER trg_bitacora_operaciones_inmutable
    BEFORE UPDATE OR DELETE ON auditoria_bc.bitacora_operaciones
    FOR EACH ROW EXECUTE FUNCTION auditoria_bc.impedir_modificacion();
