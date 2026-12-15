-- Reemplaza la clave demo pública por CLAVE_DEMO (variable de entorno). Solo para la nube.
-- crypt() genera un hash BCrypt compatible con BCrypt.Net, el que usa el servicio Auth.
\getenv clave CLAVE_DEMO
CREATE EXTENSION IF NOT EXISTS pgcrypto;
SET LOCAL search_path TO public, extensions;
UPDATE auth_bc.usuarios
SET password_hash = crypt(:'clave', gen_salt('bf', 12))
WHERE password_hash = '$2a$12$8IFwAuRD1z4tChTG5lzowugGet7uxQntd9mbVJW/4CYTzOzadEe8S';
