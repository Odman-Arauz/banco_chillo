-- ===================================================
-- Esquema 03: Operaciones de Ventanilla y Límites (Cajeros)
-- Issue #22 · SPEC-0004 · ADR-0003 · ADR-0007
-- Tablas append-only: sin UPDATE ni DELETE sobre operaciones.
-- ===================================================

CREATE SCHEMA IF NOT EXISTS cajeros_bc;

CREATE TABLE IF NOT EXISTS cajeros_bc.operaciones_ventanilla (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    sesion_caja_id UUID NOT NULL REFERENCES cajeros_bc.sesiones_caja(id),
    tipo VARCHAR(10) NOT NULL CHECK (tipo IN ('DEPOSITO', 'RETIRO')),
    numero_cuenta VARCHAR(20) NOT NULL, -- Referencia lógica a cuentas_bc.cuentas
    monto NUMERIC(14, 2) NOT NULL CHECK (monto > 0),
    clave_idempotencia UUID UNIQUE NOT NULL,
    requiere_autorizacion BOOLEAN NOT NULL DEFAULT FALSE,
    supervisor_id UUID NULL, -- Referencia lógica a auth_bc.usuarios
    referencia VARCHAR(100),
    cajero_id UUID NOT NULL, -- Referencia lógica a auth_bc.usuarios
    creado_en TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT chk_operaciones_autorizacion_supervisor
        CHECK (NOT requiere_autorizacion OR supervisor_id IS NOT NULL)
);

CREATE INDEX IF NOT EXISTS idx_operaciones_ventanilla_sesion_creado
    ON cajeros_bc.operaciones_ventanilla (sesion_caja_id, creado_en);

CREATE INDEX IF NOT EXISTS idx_operaciones_ventanilla_cuenta_creado
    ON cajeros_bc.operaciones_ventanilla (numero_cuenta, creado_en DESC);

-- Función y trigger append-only: los ajustes se realizan con operaciones de reverso.
CREATE OR REPLACE FUNCTION cajeros_bc.impedir_modificacion_operaciones()
RETURNS TRIGGER AS $$
BEGIN
    RAISE EXCEPTION 'La tabla %.% es inmutable (append-only): no se permite %',
        TG_TABLE_SCHEMA, TG_TABLE_NAME, TG_OP;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_operaciones_ventanilla_inmutables ON cajeros_bc.operaciones_ventanilla;
CREATE TRIGGER trg_operaciones_ventanilla_inmutables
    BEFORE UPDATE OR DELETE ON cajeros_bc.operaciones_ventanilla
    FOR EACH ROW EXECUTE FUNCTION cajeros_bc.impedir_modificacion_operaciones();

CREATE TABLE IF NOT EXISTS cajeros_bc.limites_operacion (
    id SERIAL PRIMARY KEY,
    rol VARCHAR(50) NOT NULL, -- Referencia lógica a auth_bc.roles(codigo)
    tipo VARCHAR(10) NOT NULL CHECK (tipo IN ('DEPOSITO', 'RETIRO')),
    monto_maximo NUMERIC(14, 2) NOT NULL CHECK (monto_maximo > 0),
    UNIQUE (rol, tipo)
);
