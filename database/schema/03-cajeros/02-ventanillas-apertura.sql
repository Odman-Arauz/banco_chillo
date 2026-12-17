-- Esquema 03: Catálogos, asignaciones y apertura de caja.

CREATE SCHEMA IF NOT EXISTS cajeros_bc;

CREATE TABLE IF NOT EXISTS cajeros_bc.denominaciones (
    id SERIAL PRIMARY KEY,
    tipo VARCHAR(10) NOT NULL CHECK (tipo IN ('BILLETE', 'MONEDA')),
    valor NUMERIC(6, 2) NOT NULL CHECK (valor > 0),
    activa BOOLEAN NOT NULL DEFAULT TRUE,
    CONSTRAINT uq_denominaciones_tipo_valor UNIQUE (tipo, valor),
    CONSTRAINT uq_denominaciones_id_valor UNIQUE (id, valor)
);

CREATE TABLE IF NOT EXISTS cajeros_bc.asignaciones_ventanilla (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    ventanilla_id INT NOT NULL REFERENCES cajeros_bc.ventanillas(id),
    cajero_id UUID NOT NULL, -- Referencia lógica a auth_bc.usuarios
    vigente_desde TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    vigente_hasta TIMESTAMP WITH TIME ZONE,
    asignado_por UUID NOT NULL, -- Referencia lógica a auth_bc.usuarios
    CONSTRAINT chk_asignaciones_vigencia
        CHECK (vigente_hasta IS NULL OR vigente_hasta >= vigente_desde)
);

CREATE INDEX IF NOT EXISTS ix_asignaciones_ventanilla_cajero
    ON cajeros_bc.asignaciones_ventanilla (cajero_id, vigente_desde DESC);

CREATE UNIQUE INDEX IF NOT EXISTS ux_asignacion_vigente_ventanilla
    ON cajeros_bc.asignaciones_ventanilla (ventanilla_id)
    WHERE vigente_hasta IS NULL;

CREATE TABLE IF NOT EXISTS cajeros_bc.apertura_denominaciones (
    id BIGSERIAL PRIMARY KEY,
    sesion_caja_id UUID NOT NULL REFERENCES cajeros_bc.sesiones_caja(id),
    denominacion_id INT NOT NULL,
    valor_unitario NUMERIC(6, 2) NOT NULL,
    cantidad INT NOT NULL CHECK (cantidad >= 0),
    subtotal NUMERIC(14, 2) GENERATED ALWAYS AS (valor_unitario * cantidad) STORED,
    CONSTRAINT fk_apertura_denominaciones_catalogo
        FOREIGN KEY (denominacion_id, valor_unitario)
        REFERENCES cajeros_bc.denominaciones (id, valor),
    CONSTRAINT uq_apertura_denominaciones_sesion UNIQUE (sesion_caja_id, denominacion_id)
);

CREATE INDEX IF NOT EXISTS ix_apertura_denominaciones_sesion
    ON cajeros_bc.apertura_denominaciones (sesion_caja_id);

CREATE OR REPLACE FUNCTION cajeros_bc.impedir_modificacion_apertura()
RETURNS TRIGGER AS $$
BEGIN
    RAISE EXCEPTION 'La tabla %.% es inmutable (append-only): no se permite %',
        TG_TABLE_SCHEMA, TG_TABLE_NAME, TG_OP;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_apertura_denominaciones_inmutables
    ON cajeros_bc.apertura_denominaciones;
CREATE TRIGGER trg_apertura_denominaciones_inmutables
    BEFORE UPDATE OR DELETE ON cajeros_bc.apertura_denominaciones
    FOR EACH ROW EXECUTE FUNCTION cajeros_bc.impedir_modificacion_apertura();

DROP TRIGGER IF EXISTS trg_apertura_denominaciones_no_truncate
    ON cajeros_bc.apertura_denominaciones;
CREATE TRIGGER trg_apertura_denominaciones_no_truncate
    BEFORE TRUNCATE ON cajeros_bc.apertura_denominaciones
    FOR EACH STATEMENT EXECUTE FUNCTION cajeros_bc.impedir_modificacion_apertura();
