-- ===================================================
-- Esquema 03: Operaciones de Ventanilla y Cajeros
-- ===================================================

CREATE SCHEMA IF NOT EXISTS cajeros_bc;

CREATE TABLE IF NOT EXISTS cajeros_bc.agencias (
    id SERIAL PRIMARY KEY,
    codigo VARCHAR(20) UNIQUE NOT NULL,
    nombre VARCHAR(120) NOT NULL,
    direccion TEXT NOT NULL,
    telefono VARCHAR(20),
    ciudad VARCHAR(80) NOT NULL,
    estado VARCHAR(20) NOT NULL DEFAULT 'ACTIVA',
    CONSTRAINT chk_agencias_estado CHECK (estado IN ('ACTIVA', 'INACTIVA'))
);

CREATE TABLE IF NOT EXISTS cajeros_bc.ventanillas (
    id SERIAL PRIMARY KEY,
    agencia_id INT NOT NULL REFERENCES cajeros_bc.agencias(id),
    numero_ventanilla INT NOT NULL,
    tipo VARCHAR(50) NOT NULL DEFAULT 'GENERAL',
    estado VARCHAR(20) NOT NULL DEFAULT 'DISPONIBLE',
    CONSTRAINT chk_ventanillas_numero CHECK (numero_ventanilla BETWEEN 1 AND 50),
    CONSTRAINT chk_ventanillas_tipo CHECK (tipo IN ('GENERAL', 'PREFERENCIAL', 'EMPRESARIAL')),
    CONSTRAINT chk_ventanillas_estado CHECK (estado IN ('DISPONIBLE', 'OCUPADA', 'INACTIVA')),
    UNIQUE (agencia_id, numero_ventanilla)
);

CREATE TABLE IF NOT EXISTS cajeros_bc.sesiones_caja (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    ventanilla_id INT NOT NULL REFERENCES cajeros_bc.ventanillas(id),
    cajero_id UUID NOT NULL, -- Referencia lógica a auth_bc.usuarios
    fecha_apertura TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    fecha_cierre TIMESTAMP WITH TIME ZONE,
    saldo_inicial NUMERIC(14, 2) NOT NULL,
    saldo_final_teorico NUMERIC(14, 2),
    saldo_final_declarado NUMERIC(14, 2),
    diferencia NUMERIC(14, 2) DEFAULT 0,
    estado VARCHAR(20) NOT NULL DEFAULT 'ABIERTA',
    CONSTRAINT chk_sesiones_caja_estado
        CHECK (estado IN ('ABIERTA', 'CERRADA', 'CUADRADA', 'DESCUADRADA')),
    observaciones TEXT
);

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'chk_agencias_estado'
                   AND conrelid = 'cajeros_bc.agencias'::regclass) THEN
        ALTER TABLE cajeros_bc.agencias
            ADD CONSTRAINT chk_agencias_estado CHECK (estado IN ('ACTIVA', 'INACTIVA'));
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'chk_ventanillas_numero'
                   AND conrelid = 'cajeros_bc.ventanillas'::regclass) THEN
        ALTER TABLE cajeros_bc.ventanillas
            ADD CONSTRAINT chk_ventanillas_numero CHECK (numero_ventanilla BETWEEN 1 AND 50);
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'chk_ventanillas_tipo'
                   AND conrelid = 'cajeros_bc.ventanillas'::regclass) THEN
        ALTER TABLE cajeros_bc.ventanillas
            ADD CONSTRAINT chk_ventanillas_tipo CHECK (tipo IN ('GENERAL', 'PREFERENCIAL', 'EMPRESARIAL'));
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'chk_ventanillas_estado'
                   AND conrelid = 'cajeros_bc.ventanillas'::regclass) THEN
        ALTER TABLE cajeros_bc.ventanillas
            ADD CONSTRAINT chk_ventanillas_estado CHECK (estado IN ('DISPONIBLE', 'OCUPADA', 'INACTIVA'));
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'chk_sesiones_caja_estado'
                   AND conrelid = 'cajeros_bc.sesiones_caja'::regclass) THEN
        ALTER TABLE cajeros_bc.sesiones_caja
            ADD CONSTRAINT chk_sesiones_caja_estado
            CHECK (estado IN ('ABIERTA', 'CERRADA', 'CUADRADA', 'DESCUADRADA'));
    END IF;
    ALTER TABLE cajeros_bc.agencias ALTER COLUMN estado SET NOT NULL;
    ALTER TABLE cajeros_bc.ventanillas ALTER COLUMN numero_ventanilla SET NOT NULL;
    ALTER TABLE cajeros_bc.ventanillas ALTER COLUMN tipo SET NOT NULL;
    ALTER TABLE cajeros_bc.ventanillas ALTER COLUMN estado SET NOT NULL;
    ALTER TABLE cajeros_bc.sesiones_caja ALTER COLUMN estado SET NOT NULL;
END;
$$;

CREATE UNIQUE INDEX IF NOT EXISTS ux_sesion_abierta_ventanilla
    ON cajeros_bc.sesiones_caja (ventanilla_id)
    WHERE estado = 'ABIERTA';

CREATE UNIQUE INDEX IF NOT EXISTS ux_sesion_abierta_cajero
    ON cajeros_bc.sesiones_caja (cajero_id)
    WHERE estado = 'ABIERTA';
