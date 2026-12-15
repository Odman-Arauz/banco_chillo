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

