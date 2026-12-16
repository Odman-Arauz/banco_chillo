# SPEC-0001 (Parte D): Consultas de Usuarios, Historial de Accesos y Evento de Inicio de Sesión

- **Issue:** #51 (Épica #1 · Semana 7)
- **Servicio:** `src/services/auth/`
- **Rama:** `feat/51-consulta-usuarios`

---

## 1. Propósito y Alcance

Agregar las consultas de lectura (`GET`) del módulo Auth y la publicación transaccional del evento `auth.sesion.iniciada` mediante Outbox Pattern (`auth_bc.outbox_mensajes`):

1. Listado paginado y filtrado de usuarios con identificación enmascarada (`300000****`) y sin exponer `passwordHash` ni `mfaSecreto`.
2. Detalle de usuario por `id`, perfil del usuario autenticado (`sub`) y catálogo de roles.
3. Historial de intentos de acceso por usuario (del más reciente al más antiguo, paginado).
4. Registro en `auth_bc.outbox_mensajes` del evento `auth.sesion.iniciada` en la misma transacción que guarda el acceso exitoso.

---

## 2. Contratos de Endpoints

| Método | Ruta | Acceso | Respuestas |
|---|---|---|---|
| `GET` | `/api/v1/auth/usuarios?busqueda=&rol=&estado=&pagina=1&tamanio=20` | `ROLE_SUPERADMIN`, `ROLE_ADMIN` | `200`, `400`, `401`, `403` |
| `GET` | `/api/v1/auth/usuarios/{id}` | `ROLE_SUPERADMIN`, `ROLE_ADMIN` | `200`, `401`, `403`, `404` |
| `GET` | `/api/v1/auth/usuarios/{id}/intentos?pagina=1&tamanio=20` | `ROLE_SUPERADMIN`, `ROLE_ADMIN`, `ROLE_AUDITOR` | `200`, `400`, `401`, `403`, `404` |
| `GET` | `/api/v1/auth/perfil` | Autenticado | `200`, `401` |
| `GET` | `/api/v1/auth/roles` | `ROLE_SUPERADMIN`, `ROLE_ADMIN` | `200`, `401`, `403` |

### Reglas de Seguridad en Lecturas
- Todas las consultas usan `AsNoTracking()` y proyección explícita (`Select`) en EF Core hacia DTOs que **no** incluyen `PasswordHash` ni `MfaSecreto`.
- En `GET /api/v1/auth/usuarios`, la identificación se devuelve enmascarada conservando los primeros 6 caracteres y reemplazando el resto por `****` (ej. `300000****`).
- `tamanio` debe estar entre `1` y `100` (`pagina >= 1`); valores fuera de rango devuelven HTTP `400`.

---

## 3. Evento `auth.sesion.iniciada` y Outbox (`auth_bc.outbox_mensajes`)

- **Tabla:** `auth_bc.outbox_mensajes` (`database/schema/01-auth/04-outbox.sql`) con RLS habilitado sin políticas.
- **Disparo:** Se encola dentro de la misma transacción que registra el acceso exitoso:
  - En `IniciarSesion`, cuando el usuario **no** tiene MFA habilitado.
  - En `VerificarMfa`, cuando el segundo factor se valida correctamente.
  - En intentos fallidos **no** se encola ningún evento.
- **Contrato del evento (exchange `banco_chillo.eventos`, routing key `auth.sesion.iniciada`):**
  ```json
  {
    "eventoId": "uuid",
    "tipo": "auth.sesion.iniciada",
    "ocurridoEn": "2026-12-22T15:04:05Z",
    "usuarioId": "uuid",
    "servicioOrigen": "auth",
    "ipOrigen": "127.0.0.1",
    "correlacionId": "uuid",
    "datos": { "mfa": true }
  }
  ```
- **Nota de integración (#45):** Mientras el Issue #45 (`BancoChillo.BuildingBlocks.Mensajeria`) no se encuentre fusionado en `develop`, `BancoChillo.Auth` utiliza la interfaz local `IPublicadorEventos` y `PublicadorEventosOutbox` persistiendo en `auth_bc.outbox_mensajes` con el contrato oficial acordado.

---

## 4. Estado de `TokenDesarrolloController`

De acuerdo con la regla 3 del paso 4 del Issue #51 (*"Si alguien aún lo necesita, deja el controlador y anótalo como pendiente: no rompas el trabajo de los demás"*), `TokenDesarrolloController` **permanece temporalmente** en `BancoChillo.Auth.Api` (solo activo en entorno `Development`) mientras siguen abiertos los Issues de migración al login real en PWA (#50), Postman (#52) y escritorio (#62).
