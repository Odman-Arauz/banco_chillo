-- Datos sintéticos para la cuenta semilla del Issue #27.
INSERT INTO cuentas_bc.socios (
    id, cedula, nombres, apellidos, fecha_nacimiento, email, telefono, direccion, estado
) VALUES (
    1, '1710034065', 'Socio', 'Prueba', DATE '1990-01-15',
    'socio.prueba@ejemplo.test', '022000000', 'Calle Ficticia 123', 'ACTIVO'
) ON CONFLICT (cedula) DO UPDATE SET
    nombres = EXCLUDED.nombres,
    apellidos = EXCLUDED.apellidos,
    fecha_nacimiento = EXCLUDED.fecha_nacimiento,
    email = EXCLUDED.email,
    telefono = EXCLUDED.telefono,
    direccion = EXCLUDED.direccion,
    estado = EXCLUDED.estado;

INSERT INTO cuentas_bc.cuentas (
    numero, socio_id, tipo, moneda, saldo_disponible, saldo_contable, activa
) VALUES (
    '2200000001', 1, 'AHORROS', 'USD', 1250.50, 1250.50, TRUE
) ON CONFLICT (numero) DO UPDATE SET
    socio_id = EXCLUDED.socio_id,
    tipo = EXCLUDED.tipo,
    moneda = EXCLUDED.moneda,
    saldo_disponible = EXCLUDED.saldo_disponible,
    saldo_contable = EXCLUDED.saldo_contable,
    activa = EXCLUDED.activa;
