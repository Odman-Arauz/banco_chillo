-- Issue #46: un cajero solo puede tener una asignación de ventanilla vigente.

CREATE UNIQUE INDEX IF NOT EXISTS ux_asignacion_vigente_cajero
    ON cajeros_bc.asignaciones_ventanilla (cajero_id)
    WHERE vigente_hasta IS NULL;
