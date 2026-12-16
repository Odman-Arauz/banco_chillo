-- ===================================================
-- Esquema 01 (Ampliación S6): MFA TOTP y control anti-reuso
-- Issue #44 · SPEC-0001
-- Script idempotente sobre la tabla existente auth_bc.usuarios.
-- ===================================================

ALTER TABLE auth_bc.usuarios
    ADD COLUMN IF NOT EXISTS mfa_ultimo_paso BIGINT;

ALTER TABLE auth_bc.usuarios
    ALTER COLUMN mfa_secreto TYPE VARCHAR(255);
