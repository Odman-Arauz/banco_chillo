-- Garantiza que un reintento de un servicio no duplique el mismo movimiento.
CREATE UNIQUE INDEX IF NOT EXISTS ux_movimientos_idempotencia
    ON cuentas_bc.movimientos(cuenta_id, id_operacion_origen, tipo)
    WHERE id_operacion_origen IS NOT NULL;

-- Las semillas ocupan los números 2200000001 a 2200000008.
CREATE SEQUENCE IF NOT EXISTS cuentas_bc.seq_numero_cuenta
    START WITH 2200000100
    INCREMENT BY 1
    NO CYCLE;
