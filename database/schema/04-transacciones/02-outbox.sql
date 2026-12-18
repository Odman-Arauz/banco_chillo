-- Esquema de eventos Outbox del microservicio Transacciones.

CREATE SCHEMA IF NOT EXISTS transacciones_bc;

CREATE TABLE IF NOT EXISTS transacciones_bc.outbox (
    evento_id UUID PRIMARY KEY,
    tipo VARCHAR(150) NOT NULL,
    ocurrido_en TIMESTAMP WITH TIME ZONE NOT NULL,
    usuario_id UUID NOT NULL,
    servicio_origen VARCHAR(50) NOT NULL,
    ip_origen VARCHAR(45),
    correlacion_id UUID NOT NULL,
    datos JSONB NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_outbox_tipo_ocurrido_en
    ON transacciones_bc.outbox(tipo, ocurrido_en);

CREATE OR REPLACE FUNCTION transacciones_bc.impedir_modificacion_outbox()
RETURNS TRIGGER AS $$
BEGIN
    RAISE EXCEPTION 'La tabla %.% es inmutable (append-only): no se permite %',
        TG_TABLE_SCHEMA, TG_TABLE_NAME, TG_OP;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_outbox_inmutable ON transacciones_bc.outbox;
CREATE TRIGGER trg_outbox_inmutable
    BEFORE UPDATE OR DELETE ON transacciones_bc.outbox
    FOR EACH ROW EXECUTE FUNCTION transacciones_bc.impedir_modificacion_outbox();

DROP TRIGGER IF EXISTS trg_outbox_no_truncate ON transacciones_bc.outbox;
CREATE TRIGGER trg_outbox_no_truncate
    BEFORE TRUNCATE ON transacciones_bc.outbox
    FOR EACH STATEMENT EXECUTE FUNCTION transacciones_bc.impedir_modificacion_outbox();
