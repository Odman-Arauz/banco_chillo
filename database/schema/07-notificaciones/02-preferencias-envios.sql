-- ===================================================
-- Esquema 07 (parte 2): preferencias del socio, suscripciones push y bitácora de envíos
-- Issue #24 · Épica #10
-- El script puede ejecutarse varias veces sin error.
-- ===================================================

-- Preferencias por canal. usuario_id es una referencia lógica a auth_bc.usuarios (otro microservicio).
CREATE TABLE IF NOT EXISTS notificaciones_bc.preferencias (
    usuario_id UUID NOT NULL,
    canal VARCHAR(10) NOT NULL CHECK (canal IN ('EMAIL', 'SMS', 'PUSH')),
    habilitado BOOLEAN NOT NULL DEFAULT FALSE,
    destino VARCHAR(150),                         -- correo, celular 09XXXXXXXX o NULL para PUSH
    actualizado_en TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (usuario_id, canal)
);

-- Suscripciones Web Push (objeto PushSubscription del navegador).
CREATE TABLE IF NOT EXISTS notificaciones_bc.suscripciones_push (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    usuario_id UUID NOT NULL,
    endpoint TEXT UNIQUE NOT NULL,
    clave_p256dh TEXT NOT NULL,
    clave_auth TEXT NOT NULL,
    activa BOOLEAN NOT NULL DEFAULT TRUE,
    creado_en TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_suscripciones_push_usuario
    ON notificaciones_bc.suscripciones_push (usuario_id);

-- Bitácora de envíos. Append-only: cada reintento es una fila nueva.
CREATE TABLE IF NOT EXISTS notificaciones_bc.envios (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    evento_id UUID,                               -- NULL en los envíos de prueba
    usuario_id UUID NOT NULL,
    plantilla_codigo VARCHAR(50) NOT NULL,
    canal VARCHAR(10) NOT NULL CHECK (canal IN ('EMAIL', 'SMS', 'PUSH')),
    destino_enmascarado VARCHAR(150) NOT NULL,    -- ej. s***@bancochillo.test (nunca el destino completo)
    estado VARCHAR(10) NOT NULL CHECK (estado IN ('ENVIADO', 'FALLIDO')),
    detalle_error TEXT,
    creado_en TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_envios_usuario_fecha
    ON notificaciones_bc.envios (usuario_id, creado_en DESC);

CREATE OR REPLACE FUNCTION notificaciones_bc.impedir_modificacion()
RETURNS TRIGGER AS $$
BEGIN
    RAISE EXCEPTION 'La tabla %.% es inmutable (append-only): no se permite %',
        TG_TABLE_SCHEMA, TG_TABLE_NAME, TG_OP;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_envios_inmutable ON notificaciones_bc.envios;
CREATE TRIGGER trg_envios_inmutable
    BEFORE UPDATE OR DELETE ON notificaciones_bc.envios
    FOR EACH ROW EXECUTE FUNCTION notificaciones_bc.impedir_modificacion();
