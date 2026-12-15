# SPEC-0001 (Parte B): API de Registro y Login con JWT (sin MFA)

- **Issue:** #17 (Épica #1)
- **Servicio:** `src/services/auth/`
- **Rama:** `feat/17-login-jwt`

---

## 1. Propósito y Alcance

Implementar los casos de uso reales de **Inicio de Sesión (`POST /api/v1/auth/login`)** y **Registro de Usuarios (`POST /api/v1/auth/registro`)** en `BancoChillo.Auth`, reemplazando la dependencia del token de desarrollo (`TokenDesarrolloController`, que permanece temporalmente hasta Semana 6).

---

## 2. Decisiones Técnicas del Issue #17

### 2.1 Librería externa agregada: `BCrypt.Net-Next`
- **Proyecto:** `BancoChillo.Auth.Infrastructure`
- **Versión:** `4.2.0`
- **Motivo:** Hashing seguro de contraseñas con factor de costo 12 (`$2a$12$...`), compatible con los hashes BCrypt sembrados en `database/seeds/02-auth-usuarios-demo.sql`. No requiere ADR adicional porque su uso ya está aprobado en la Épica #1.

### 2.2 Código HTTP para cuenta bloqueada: **422 Unprocessable Entity**
- Se eligió **HTTP 422 (`ExcepcionDominio`)** en lugar de `423 Locked`.
- **Justificación:** El manejador global compartido (`ManejadorExcepcionesGlobal` en `BancoChillo.BuildingBlocks.Infrastructure`) traduce automáticamente toda `ExcepcionDominio` a RFC 7807 `ProblemDetails` con estado `422` ("Regla de negocio incumplida") y un mensaje explícito para el cliente: *"La cuenta se encuentra bloqueada temporalmente por múltiples intentos fallidos. Intente nuevamente en 15 minutos."* Así se mantiene la consistencia en toda la plataforma sin alterar componentes compartidos de otros microservicios.

---

## 3. Reglas de Negocio y Seguridad

1. **Validación de cédula ecuatoriana (`Identificacion`):** Value Object en Domain que valida 10 dígitos numéricos, provincia (`01..24` o `30` de prueba), tercer dígito `< 6` y dígito verificador por módulo 10; ante error lanza `ExcepcionDominio` (422).
2. **Política de contraseña en registro:** Mínimo 8 caracteres, al menos 1 mayúscula, 1 número y 1 símbolo; correo único e identificación única (`ExcepcionConflicto` → 409).
3. **Bloqueo tras 3 intentos fallidos:** Al 3.º fallo consecutivo la cuenta pasa a `BLOQUEADO` con `bloqueado_hasta = ahora + 15 minutos`.
4. **Respuesta genérica de credenciales inválidas:** Cuando la identificación no existe o la contraseña es incorrecta, responde HTTP `401 Unauthorized` con `"Credenciales inválidas."` sin revelar si el usuario existe.
5. **Bitácora obligatoria:** Cada intento de login (exitoso o fallido) inserta una fila inmutable en `auth_bc.intentos_acceso`.

---

## 4. Contratos de Endpoints

### `POST /api/v1/auth/login` (`[AllowAnonymous]`)
- **Request:** `{ "identificacion": "3000000046", "clave": "Demo#2026" }`
- **Response `200 OK`:**
  ```json
  {
    "accessToken": "<jwt>",
    "expiraEn": "2026-12-06T02:30:00+00:00",
    "roles": ["ROLE_CAJERO"]
  }
  ```
- **Errores:** `400` validación de campos · `401` credenciales inválidas · `422` cuenta bloqueada temporalmente.

### `POST /api/v1/auth/registro` (`[Authorize(Roles = "ROLE_SUPERADMIN,ROLE_ADMIN")]`)
- **Request:** `{ "identificacion", "nombres", "apellidos", "correo", "telefono", "clave", "codigoRol" }`
- **Response `201 Created`:** `{ "id", "identificacion", "nombres", "apellidos", "correo", "estado", "roles" }`
- **Errores:** `400` validación · `401` sin token · `403` sin rol administrativo · `404` rol inexistente · `409` correo o cédula duplicada · `422` cédula inválida.
