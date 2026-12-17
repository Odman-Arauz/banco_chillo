-- Esquema 05: Productos y solicitudes de crédito.

CREATE SCHEMA IF NOT EXISTS creditos_bc;

CREATE TABLE IF NOT EXISTS creditos_bc.productos_credito (
    id SERIAL PRIMARY KEY,
    codigo VARCHAR(30) NOT NULL UNIQUE,
    nombre VARCHAR(100) NOT NULL,
    tasa_anual NUMERIC(7, 4) NOT NULL CHECK (tasa_anual >= 0),
    monto_minimo NUMERIC(14, 2) NOT NULL CHECK (monto_minimo > 0),
    monto_maximo NUMERIC(14, 2) NOT NULL CHECK (monto_maximo >= monto_minimo),
    plazo_minimo_meses INT NOT NULL CHECK (plazo_minimo_meses > 0),
    plazo_maximo_meses INT NOT NULL CHECK (plazo_maximo_meses >= plazo_minimo_meses),
    activo BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE IF NOT EXISTS creditos_bc.solicitudes_credito (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    socio_id UUID NOT NULL, -- Referencia lógica a cuentas_bc.socios
    producto_id INT NOT NULL REFERENCES creditos_bc.productos_credito(id),
    monto NUMERIC(14, 2) NOT NULL CHECK (monto > 0),
    plazo_meses INT NOT NULL CHECK (plazo_meses > 0),
    sistema_amortizacion VARCHAR(10) NOT NULL
        CHECK (sistema_amortizacion IN ('FRANCES', 'ALEMAN')),
    tasa_aplicada NUMERIC(7, 4) NOT NULL CHECK (tasa_aplicada >= 0),
    estado VARCHAR(20) NOT NULL DEFAULT 'SIMULADA'
        CHECK (estado IN ('SIMULADA', 'SOLICITADA', 'APROBADA', 'RECHAZADA')),
    creado_en TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS ix_solicitudes_credito_socio_creado
    ON creditos_bc.solicitudes_credito (socio_id, creado_en DESC);
