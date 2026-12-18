-- Esquema 02: Socios, cuentas y libro mayor del microservicio Cuentas.

CREATE SCHEMA IF NOT EXISTS cuentas_bc;

CREATE TABLE IF NOT EXISTS cuentas_bc.socios (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    identificacion VARCHAR(13) NOT NULL UNIQUE,
    nombres VARCHAR(120) NOT NULL,
    apellidos VARCHAR(120) NOT NULL,
    correo VARCHAR(120) NOT NULL,
    telefono VARCHAR(20),
    fecha_nacimiento DATE NOT NULL,
    usuario_id UUID UNIQUE, -- Referencia lógica a auth_bc.usuarios (NULL si el socio no tiene acceso web)
    estado VARCHAR(20) NOT NULL DEFAULT 'ACTIVO'
        CHECK (estado IN ('ACTIVO', 'INACTIVO')),
    creado_en TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    actualizado_en TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS cuentas_bc.tipos_cuenta (
    id SERIAL PRIMARY KEY,
    codigo VARCHAR(30) NOT NULL UNIQUE,
    nombre VARCHAR(80) NOT NULL,
    tasa_interes_anual NUMERIC(7, 4) NOT NULL DEFAULT 0
        CHECK (tasa_interes_anual >= 0)
);

CREATE TABLE IF NOT EXISTS cuentas_bc.cuentas (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    numero VARCHAR(20) NOT NULL UNIQUE,
    socio_id UUID NOT NULL REFERENCES cuentas_bc.socios(id),
    tipo_cuenta_id INT NOT NULL REFERENCES cuentas_bc.tipos_cuenta(id),
    saldo_disponible NUMERIC(14, 2) NOT NULL DEFAULT 0
        CHECK (saldo_disponible >= 0),
    saldo_contable NUMERIC(14, 2) NOT NULL DEFAULT 0,
    estado VARCHAR(20) NOT NULL DEFAULT 'ACTIVA'
        CHECK (estado IN ('ACTIVA', 'BLOQUEADA', 'CERRADA')),
    fecha_apertura TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    version INT NOT NULL DEFAULT 1 CHECK (version > 0)
);

CREATE INDEX IF NOT EXISTS ix_cuentas_socio_id
    ON cuentas_bc.cuentas(socio_id);

CREATE TABLE IF NOT EXISTS cuentas_bc.movimientos (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    cuenta_id UUID NOT NULL REFERENCES cuentas_bc.cuentas(id),
    tipo VARCHAR(10) NOT NULL CHECK (tipo IN ('CREDITO', 'DEBITO')),
    monto NUMERIC(14, 2) NOT NULL CHECK (monto > 0),
    saldo_resultante NUMERIC(14, 2) NOT NULL CHECK (saldo_resultante >= 0),
    referencia VARCHAR(100) NOT NULL,
    origen VARCHAR(20) NOT NULL
        CHECK (origen IN ('VENTANILLA', 'TRANSFERENCIA', 'AJUSTE')),
    id_operacion_origen UUID,
    creado_en TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS ix_movimientos_cuenta_creado_en
    ON cuentas_bc.movimientos(cuenta_id, creado_en DESC);

CREATE UNIQUE INDEX IF NOT EXISTS ux_movimientos_id_operacion_origen
    ON cuentas_bc.movimientos(id_operacion_origen)
    WHERE id_operacion_origen IS NOT NULL;

CREATE OR REPLACE FUNCTION cuentas_bc.impedir_modificacion()
RETURNS TRIGGER AS $$
BEGIN
    RAISE EXCEPTION 'La tabla %.% es inmutable (append-only): no se permite %',
        TG_TABLE_SCHEMA, TG_TABLE_NAME, TG_OP;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_movimientos_inmutables ON cuentas_bc.movimientos;
CREATE TRIGGER trg_movimientos_inmutables
    BEFORE UPDATE OR DELETE ON cuentas_bc.movimientos
    FOR EACH ROW EXECUTE FUNCTION cuentas_bc.impedir_modificacion();

DROP TRIGGER IF EXISTS trg_movimientos_no_truncate ON cuentas_bc.movimientos;
CREATE TRIGGER trg_movimientos_no_truncate
    BEFORE TRUNCATE ON cuentas_bc.movimientos
    FOR EACH STATEMENT EXECUTE FUNCTION cuentas_bc.impedir_modificacion();
