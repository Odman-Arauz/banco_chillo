-- Usuarios que conservan el hash de la clave demo publicada en database/seeds/02-auth-usuarios-demo.sql.
SELECT count(*) FROM auth_bc.usuarios
WHERE password_hash = '$2a$12$8IFwAuRD1z4tChTG5lzowugGet7uxQntd9mbVJW/4CYTzOzadEe8S';
