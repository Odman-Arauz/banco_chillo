# SPEC-0001 (Parte C): Segundo Factor (MFA/TOTP), Renovación de Token y Cierre de Sesión

- **Issue:** #44 (Épica #1 · Semana 6)
- **Servicio:** `src/services/auth/`
- **Rama:** `feat/44-mfa-refresh-token`

---

## 1. Propósito y Alcance

Completar el ciclo de sesión segura en `BancoChillo.Auth`:
1. **Segundo factor (MFA) con TOTP** compatible con Google Authenticator y Microsoft Authenticator.
2. **Renovación de sesión (`refresh_tokens`)** con rotación obligatoria y detección de reúso/robo.
3. **Cierre de sesión** revocando el refresh token vigente.

---

## 2. Flujos de Inicio de Sesión

### 2.1 Flujo A — Usuario sin MFA habilitado (`mfa_habilitado = false`)
1. El cliente envía `POST /api/v1/auth/login` con `{ "identificacion", "clave" }`.
2. Auth verifica credenciales, registra intento exitoso en `auth_bc.intentos_acceso`, emite `accessToken` (JWT con audiencia `BancoChillo.Clientes`) y genera un `refreshToken` opaco de 32 bytes aleatorios (guardando su SHA-256 en `auth_bc.refresh_tokens`).
3. Responde `200 OK`:
   ```json
   {
     "requiereMfa": false,
     "accessToken": "<jwt>",
     "expiraEn": "2026-12-20T12:15:00+00:00",
     "refreshToken": "<refresh-token>",
     "tokenDesafio": null,
     "roles": ["ROLE_CAJERO"]
   }
   ```

### 2.2 Flujo B — Usuario con MFA habilitado (`mfa_habilitado = true`)
1. El cliente envía `POST /api/v1/auth/login` con `{ "identificacion", "clave" }`.
2. Auth valida la contraseña, **no** emite `accessToken` ni `refreshToken`, y genera un `tokenDesafio` JWT de 5 minutos firmado con audiencia **`BancoChillo.Mfa`** (los demás microservicios lo rechazan con `401` porque esperan audiencia `BancoChillo.Clientes`).
3. Responde `200 OK`:
   ```json
   {
     "requiereMfa": true,
     "accessToken": null,
     "expiraEn": "2026-12-20T12:05:00+00:00",
     "refreshToken": null,
     "tokenDesafio": "<jwt-desafio-mfa>",
     "roles": []
   }
   ```
4. El cliente envía `POST /api/v1/auth/mfa/verificar` con `{ "tokenDesafio", "codigo" }` (6 dígitos).
5. Auth valida el `tokenDesafio`, descifra `mfa_secreto`, verifica el código TOTP (±1 ventana de 30 s) y valida que el paso TOTP no haya sido usado antes (`mfa_ultimo_paso`).
6. Si es válido, actualiza `mfa_ultimo_paso`, registra intento exitoso, y devuelve `200 OK` con `requiereMfa = false`, `accessToken`, `expiraEn`, `refreshToken` y `roles`.
7. Si el código es incorrecto o repetido, registra el intento fallido en `auth_bc.intentos_acceso` (aplicando el bloqueo al 3.º fallo) y responde `401 Unauthorized`.

---

## 3. Activación, Confirmación, Renovación y Cierre de Sesión

| Endpoint | Acceso | Regla principal | Respuestas |
|---|---|---|---|
| `POST /api/v1/auth/mfa/activar` | Autenticado | Genera secreto Base32, lo cifra con `IDataProtector` y devuelve `{ uriOtpauth, clave }` sin habilitar MFA todavía. | `200`, `401` |
| `POST /api/v1/auth/mfa/confirmar` | Autenticado | Valida un código TOTP contra el secreto preparado y habilita `mfa_habilitado = true` guardando `mfa_ultimo_paso`. | `204`, `400`, `401`, `422` |
| `POST /api/v1/auth/mfa/verificar` | Público | Valida `tokenDesafio` (audiencia `BancoChillo.Mfa`) y código TOTP de 6 dígitos. | `200`, `400`, `401`, `422` |
| `POST /api/v1/auth/renovar` | Público | Rota el `refreshToken` vigente. Si recibe un token **ya revocado**, revoca **todos** los refresh tokens del usuario (detección de posible robo) y responde `401`. | `200`, `400`, `401` |
| `POST /api/v1/auth/cerrar-sesion` | Autenticado | Revoca el `refreshToken` enviado si pertenece al usuario autenticado. | `204`, `400`, `401` |

---

## 4. Decisiones Técnicas y Librerías

- **Librería agregada:** `Otp.NET` (`1.4.1`) en `BancoChillo.Auth.Infrastructure` para generación de secretos Base32, URIs `otpauth://` y verificación TOTP RFC 6238 con ventana de tolerancia de ±1 intervalo de 30 segundos.
- **Cifrado en reposo del secreto TOTP:** `IDataProtectionProvider` / `IDataProtector` de ASP.NET Core (`BancoChillo.Auth.MfaSecreto`). El campo `auth_bc.usuarios.mfa_secreto` se amplía a `VARCHAR(255)` en `database/schema/01-auth/03-auth-mfa.sql`.
- **Almacenamiento seguro de refresh tokens:** Se generan 32 bytes aleatorios con `RandomNumberGenerator.GetBytes(32)` (codificados en Base64Url) y únicamente su resumen SHA-256 (64 caracteres hexadecimales) se persiste en `auth_bc.refresh_tokens`.
- **Protección contra replay TOTP:** La columna `auth_bc.usuarios.mfa_ultimo_paso` (`BIGINT`) garantiza que un mismo código de 6 dígitos no pueda utilizarse dos veces dentro de la misma ventana.
