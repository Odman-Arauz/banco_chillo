-- ===================================================
-- Semillas: Roles y Catálogos Financieros Iniciales
-- ===================================================

INSERT INTO auth_bc.roles (codigo, nombre, descripcion) VALUES
('ROLE_SUPERADMIN', 'Super Administrador', 'Acceso total a la configuración y auditoría'),
('ROLE_ADMIN', 'Administrador de Agencia', 'Gestión de personal administrativo y agencias'),
('ROLE_SUPERVISOR_CAJA', 'Supervisor de Ventanilla', 'Autorización de retiros altos y visado de arqueos'),
('ROLE_CAJERO', 'Cajero de Ventanilla', 'Operación diaria de caja, depósitos y retiros'),
('ROLE_OFICIAL_CREDITO', 'Oficial de Crédito', 'Evaluación y aprobación de préstamos'),
('ROLE_SOCIO', 'Socio / Cliente', 'Acceso a banca personal web y móvil'),
('ROLE_AUDITOR', 'Auditor de Cumplimiento', 'Consulta y verificación de bitácoras inmutables de auditoría')
ON CONFLICT (codigo) DO NOTHING;

INSERT INTO cajeros_bc.agencias (codigo, nombre, direccion, ciudad) VALUES
('AG-001', 'Agencia Matriz Los Chillos', 'Av. General Rumiñahui y San Luis', 'Sangolquí'),
('AG-002', 'Agencia Valle Centro', 'Av. Ilaló y González Suárez', 'Tumbaco')
ON CONFLICT (codigo) DO NOTHING;

-- ventanilla
-- Umbrales de operación según SPEC-0004 y RN-001:
-- - ROLE_CAJERO: retiro >= 2000.00 requiere supervisor (máximo autónomo 1999.99);
--   depósito > 5000.00 requiere declaración UAFE.
INSERT INTO cajeros_bc.limites_operacion (rol, tipo, monto_maximo) VALUES
('ROLE_CAJERO', 'RETIRO', 1999.99),
('ROLE_CAJERO', 'DEPOSITO', 5000.00),
('ROLE_SUPERVISOR_CAJA', 'RETIRO', 10000.00),
('ROLE_SUPERVISOR_CAJA', 'DEPOSITO', 50000.00)
ON CONFLICT (rol, tipo) DO NOTHING;

-- Catálogo USD de billetes y monedas para apertura y arqueo.
INSERT INTO cajeros_bc.denominaciones (tipo, valor) VALUES
('BILLETE', 100.00),
('BILLETE', 50.00),
('BILLETE', 20.00),
('BILLETE', 10.00),
('BILLETE', 5.00),
('BILLETE', 1.00),
('MONEDA', 1.00),
('MONEDA', 0.50),
('MONEDA', 0.25),
('MONEDA', 0.10),
('MONEDA', 0.05),
('MONEDA', 0.01)
ON CONFLICT (tipo, valor) DO NOTHING;

-- Ventanillas ficticias para las dos agencias de demostración.
INSERT INTO cajeros_bc.ventanillas (agencia_id, numero_ventanilla, tipo)
SELECT agencias.id, ventanillas.numero_ventanilla, 'GENERAL'
FROM (VALUES
	('AG-001', 1),
	('AG-001', 2),
	('AG-001', 3),
	('AG-002', 1),
	('AG-002', 2)
) AS ventanillas(codigo_agencia, numero_ventanilla)
JOIN cajeros_bc.agencias AS agencias ON agencias.codigo = ventanillas.codigo_agencia
ON CONFLICT (agencia_id, numero_ventanilla) DO NOTHING;

-- Productos de crédito de ejemplo para desarrollo y pruebas.
INSERT INTO creditos_bc.productos_credito
	(codigo, nombre, tasa_anual, monto_minimo, monto_maximo, plazo_minimo_meses, plazo_maximo_meses)
VALUES
	('CONSUMO', 'Consumo', 16.5000, 500.00, 20000.00, 6, 60),
	('MICROCREDITO', 'Microcrédito', 20.0000, 100.00, 10000.00, 3, 36),
	('EMERGENTE', 'Emergente', 14.5000, 100.00, 3000.00, 1, 12)
ON CONFLICT (codigo) DO NOTHING;

