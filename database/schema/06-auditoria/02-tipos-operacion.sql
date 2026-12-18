-- Extensión idempotente de tipos de operación del Issue #54.
ALTER TABLE auditoria_bc.bitacora_operaciones
    DROP CONSTRAINT IF EXISTS bitacora_operaciones_tipo_operacion_check;

ALTER TABLE auditoria_bc.bitacora_operaciones
    ADD CONSTRAINT bitacora_operaciones_tipo_operacion_check
    CHECK (
        tipo_operacion IN (
            'APERTURA_CAJA',
            'DEPOSITO',
            'RETIRO',
            'TRANSFERENCIA',
            'LOGIN',
            'CIERRE_CAJA',
            'REVERSO',
            'SOLICITUD_CREDITO',
            'GESTION_USUARIO'
        )
    );
