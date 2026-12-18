-- Issue #61: cada reverso es un nuevo asiento enlazado a su operación original.
ALTER TABLE cajeros_bc.operaciones_ventanilla
    ADD COLUMN IF NOT EXISTS operacion_reversada_id UUID;

ALTER TABLE cajeros_bc.operaciones_ventanilla
    ADD COLUMN IF NOT EXISTS motivo_reverso VARCHAR(300);

CREATE UNIQUE INDEX IF NOT EXISTS uq_operaciones_ventanilla_reversada
    ON cajeros_bc.operaciones_ventanilla (operacion_reversada_id);

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'fk_operaciones_ventanilla_reversada'
          AND conrelid = 'cajeros_bc.operaciones_ventanilla'::regclass
    ) THEN
        ALTER TABLE cajeros_bc.operaciones_ventanilla
            ADD CONSTRAINT fk_operaciones_ventanilla_reversada
            FOREIGN KEY (operacion_reversada_id)
            REFERENCES cajeros_bc.operaciones_ventanilla(id);
    END IF;

    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'chk_operaciones_ventanilla_motivo_reverso'
          AND conrelid = 'cajeros_bc.operaciones_ventanilla'::regclass
    ) THEN
        ALTER TABLE cajeros_bc.operaciones_ventanilla
            ADD CONSTRAINT chk_operaciones_ventanilla_motivo_reverso
            CHECK (operacion_reversada_id IS NULL OR motivo_reverso IS NOT NULL);
    END IF;
END;
$$;
