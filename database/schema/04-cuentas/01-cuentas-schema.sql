-- Esquema 04: Socios y Cuentas

CREATE SCHEMA IF NOT EXISTS cuentas_bc;

CREATE TABLE IF NOT EXISTS cuentas_bc.socios (
    id SERIAL PRIMARY KEY,
    cedula VARCHAR(10) UNIQUE NOT NULL,
    nombres VARCHAR(120) NOT NULL,
    apellidos VARCHAR(120) NOT NULL,
    fecha_nacimiento DATE NOT NULL,
    email VARCHAR(120),
    telefono VARCHAR(20),
    direccion VARCHAR(250),
    estado VARCHAR(20) NOT NULL DEFAULT 'ACTIVO',
    usuario_id UUID
);

CREATE TABLE IF NOT EXISTS cuentas_bc.cuentas (
    id SERIAL PRIMARY KEY,
    numero VARCHAR(20) UNIQUE NOT NULL,
    socio_id INT NOT NULL,
    tipo VARCHAR(30) NOT NULL,
    moneda VARCHAR(3) NOT NULL DEFAULT 'USD',
    saldo_disponible NUMERIC(14, 2) NOT NULL DEFAULT 0,
    saldo_contable NUMERIC(14, 2) NOT NULL DEFAULT 0,
    activa BOOLEAN NOT NULL DEFAULT TRUE
);
