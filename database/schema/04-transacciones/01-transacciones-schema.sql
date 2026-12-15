-- Esquema 04: Transferencias e idempotencia del microservicio Transacciones.

CREATE SCHEMA IF NOT EXISTS transacciones_bc;

CREATE TABLE IF NOT EXISTS transacciones_bc.transferencias (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    clave_idempotencia UUID NOT NULL UNIQUE,
    cuenta_origen VARCHAR(20) NOT NULL,
    cuenta_destino VARCHAR(20) NOT NULL,
    banco_destino VARCHAR(80),
    tipo VARCHAR(20) NOT NULL CHECK (tipo IN ('INTERNA', 'INTERBANCARIA')),
    monto NUMERIC(14, 2) NOT NULL CHECK (monto > 0),
    concepto VARCHAR(250) NOT NULL,
    estado VARCHAR(20) NOT NULL
        CHECK (estado IN ('COMPLETADA', 'RECHAZADA', 'PENDIENTE_SPI')),
    motivo_rechazo VARCHAR(250),
    solicitado_por UUID NOT NULL,
    creado_en TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT ck_transferencias_cuentas_distintas
        CHECK (cuenta_origen <> cuenta_destino)
);

CREATE INDEX IF NOT EXISTS ix_transferencias_cuenta_origen_creado_en
    ON transacciones_bc.transferencias(cuenta_origen, creado_en DESC);

CREATE TABLE IF NOT EXISTS transacciones_bc.claves_idempotencia (
    clave UUID PRIMARY KEY,
    endpoint VARCHAR(100) NOT NULL,
    hash_peticion CHAR(64) NOT NULL,
    codigo_respuesta INT NOT NULL CHECK (codigo_respuesta BETWEEN 100 AND 599),
    cuerpo_respuesta JSONB NOT NULL,
    creado_en TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    expira_en TIMESTAMP WITH TIME ZONE NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_claves_idempotencia_expira_en
    ON transacciones_bc.claves_idempotencia(expira_en);

CREATE OR REPLACE FUNCTION transacciones_bc.impedir_modificacion()
RETURNS TRIGGER AS $$
BEGIN
    RAISE EXCEPTION 'La tabla %.% es inmutable (append-only): no se permite %',
        TG_TABLE_SCHEMA, TG_TABLE_NAME, TG_OP;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_transferencias_inmutables ON transacciones_bc.transferencias;
CREATE TRIGGER trg_transferencias_inmutables
    BEFORE UPDATE OR DELETE ON transacciones_bc.transferencias
    FOR EACH ROW EXECUTE FUNCTION transacciones_bc.impedir_modificacion();

DROP TRIGGER IF EXISTS trg_transferencias_no_truncate ON transacciones_bc.transferencias;
CREATE TRIGGER trg_transferencias_no_truncate
    BEFORE TRUNCATE ON transacciones_bc.transferencias
    FOR EACH STATEMENT EXECUTE FUNCTION transacciones_bc.impedir_modificacion();
