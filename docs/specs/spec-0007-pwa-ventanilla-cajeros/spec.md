# Especificación: Interfaz PWA Responsiva en React Native — Navegación por Rol y Consumo del Gateway

- **ID:** SPEC-0007
- **Módulo:** PWA (`src/apps/pwa-banca`)
- **Estado:** En Revisión
- **Fecha:** 2026-11-30
- **Issues asociados:** Épica #7 · Issue #29 · Issue #50
- **Dependencias:** #29 (navegación y sesión base), #44 (Auth MFA/TOTP y refresh token), #46 (Cajeros apertura de caja)
- **ADR de referencia:** [ADR-0002](../../adr/ADR-0002-frontend-react-native-pwa.md), [ADR-0005](../../adr/ADR-0005-estrategia-despliegue-ci-cd.md), [ADR-0008](../../adr/ADR-0008-navegacion-pwa.md)

---

## 1. Propósito y Alcance

Evolucionar la pantalla base de la PWA (`src/apps/pwa-banca`) hacia una aplicación funcional con gestión de sesión JWT, navegación protegida por rol, consumo de endpoints reales a través del API Gateway y despliegue en Vercel con soporte instalable PWA.

### Dentro del alcance (Épica #7 — Issue #29)
- Estado global de sesión en Zustand (`src/core/sesion.ts`) con decodificación del claim `role` del JWT (`leerRoles`) y persistencia en `localStorage` bajo la clave `bc_auth_token`.
- Navegación web y móvil con React Navigation (`@react-navigation/native`, `@react-navigation/native-stack`) y rutas URL reales: `/login`, `/socio`, `/cajero`, `/admin` (incluyendo alias `/admin/agencias`).
- Pantalla de login (`LoginScreen.tsx`) con campos visuales de identificación y clave + selector **"Entrar como (desarrollo)"** conectado a `POST /api/v1/auth/token-desarrollo?rol=`.
- Protección de rutas (*guards*): redirección a `/login` si no hay sesión y pantalla de `"Acceso no autorizado"` si el rol no coincide.
- Interceptor HTTP `401` en `src/core/api.ts`: ejecuta `cerrarSesion()` y redirige a `/login`.
- Indicador permanente de estado del API Gateway (`verificarGateway()`) en la cabecera de la aplicación.
- Panel de administración (`AdminDashboardScreen.tsx`) consumiendo la lista real de agencias desde `GET /api/v1/cajeros/agencias`.
- Atajos de teclado (`F2`, `F3`, `F9`) en `AperturaCajaScreen.tsx` con avisos informativos temporales para ventanilla.
- Pruebas unitarias en Jest, verificación de lint, tipos y build web (`expo export --platform web`) para Vercel.

### Dentro del alcance (Épica #7 — Issue #50)
- Cliente HTTP `src/core/api.ts` con clase `ErrorApi` (`estado`, `mensaje`, `errores` desde ProblemDetails `detail`/`errores`), soporte `204 No Content` sin parsear JSON y header opcional `Idempotency-Key` (`claveIdempotencia`).
- Sesión en `src/core/sesion.ts` con `accessToken` y `refreshToken`, renovación compartida en un único vuelo ante `401` concurrentes (`POST /api/v1/auth/renovar`) y cierre de sesión automático si la renovación falla.
- Pantallas de autenticación en `src/features/auth/`:
  - `LoginScreen.tsx`: login real con identificación (10 dígitos) y clave (`POST /api/v1/auth/login`), manejo de `401`, `422` (`detail`) y `429`; selector de desarrollo visible solo con `__DEV__`.
  - `VerificarMfaScreen.tsx`: código TOTP de 6 dígitos (`POST /api/v1/auth/mfa/verificar`) cuando `requiereMfa: true`.
  - `ActivarMfaScreen.tsx`: obtención de secreto TOTP (`POST /api/v1/auth/mfa/activar`) y confirmación (`POST /api/v1/auth/mfa/confirmar`).
- Apertura de caja en `src/features/cajero-ventanilla/AperturaCajaScreen.tsx`: consulta `GET /api/v1/cajeros/sesiones/activa` (404 muestra formulario; 200 muestra resumen), carga denominaciones desde `GET /api/v1/cajeros/denominaciones`, cálculo en vivo en centavos enteros (`Math.round(valor * 100) * cantidad`), confirmación previa, botón deshabilitado en `$0.00` o en envío (`POST /api/v1/cajeros/sesiones/apertura`).
- Accesibilidad WCAG 2.2 AA: etiquetas visibles, errores asociados y anunciados, navegación por teclado, foco automático al primer campo con error y botones >= 44 px.

### Fuera del alcance
- Formularios transaccionales de depósitos, retiros y arqueo de caja (#57, semanas siguientes).

---

## 2. Historias de Usuario Asociadas

- **US-01 (Login de desarrollo):** Como integrante del equipo o evaluador, quiero seleccionar un rol de prueba en `/login` para obtener un JWT válido del Gateway y acceder al módulo correspondiente.
- **US-02 (Navegación protegida por rol):** Como responsable de seguridad frontend, quiero que cada ruta valide la sesión y los roles del JWT para impedir que un cajero o socio acceda a vistas administrativas.
- **US-03 (Sesión expirada):** Como usuario de la PWA, quiero que ante un error `401` del API Gateway se limpie mi sesión y vuelva automáticamente a `/login`.
- **US-04 (Gestión administrativa):** Como administrador (`ROLE_ADMIN` o `ROLE_SUPERADMIN`), quiero ver las agencias reales consultadas desde el Gateway en `/admin`.
- **US-05 (Atajos de ventanilla):** Como cajero (`ROLE_CAJERO` o `ROLE_SUPERVISOR_CAJA`), quiero usar las teclas `F2`, `F3` y `F9` en mi panel para agilizar la atención en ventanilla.

---

## 3. Reglas de Negocio y Seguridad Aplicables

- **Roles oficiales (`RolesBancarios`):** `ROLE_SOCIO`, `ROLE_CAJERO`, `ROLE_SUPERVISOR_CAJA`, `ROLE_ADMIN`, `ROLE_SUPERADMIN`.
- **Claim de roles:** En JWT generados por `BancoChillo.BuildingBlocks.Security`, el claim `role` puede venir como cadena simple (`"ROLE_ADMIN"`) cuando hay un rol o como arreglo (`["ROLE_ADMIN", "ROLE_CAJERO"]`) cuando hay múltiples.
- **Clave de almacenamiento:** El token se guarda en `bc_auth_token` (misma clave que lee `src/core/api.ts`).
- **Accesibilidad (WCAG 2.2 AA):** Uso exclusivo de tokens de `colors.ts`, textos en español, objetivos táctiles mínimos de 44 px y mensajes claros de error/estado.
- **Datos ficticios:** Cédulas, nombres y credenciales en pantalla son estrictamente ficticios.

---

## 4. Criterios de Aceptación (Gherkin)

```gherkin
Escenario: Navegación protegida
  Dado que inicio sesión (desarrollo) como ROLE_CAJERO
  Cuando intento abrir /admin
  Entonces veo "Acceso no autorizado"

Escenario: Redirección sin sesión
  Dado que no tengo un token guardado en sesión
  Cuando intento acceder a /socio, /cajero o /admin
  Entonces soy redirigido automáticamente a /login

Escenario: Sesión expirada (HTTP 401)
  Dado un token vencido o inválido
  Cuando la PWA llama a cualquier endpoint protegido y recibe 401
  Entonces se ejecuta cerrarSesion() y vuelvo a /login

Escenario: Consulta real de agencias en administración
  Dado que inicio sesión como ROLE_ADMIN
  Cuando accedo a /admin
  Entonces la PWA consulta GET /cajeros/agencias y muestra la lista de agencias (AG-001, AG-002, etc.)

Escenario: Cajero abre su caja
  Dado el "Cajero Demo" con ventanilla asignada
  Cuando inicia sesión y registra 10 billetes de 20
  Entonces ve "Caja abierta" con saldo inicial de $200.00
  Y al recargar la página sigue viendo su caja abierta

Escenario: Sesión vencida con renovación automática
  Dado un access token vencido y un refresh token vigente
  Cuando la PWA consulta un endpoint protegido
  Entonces renueva la sesión sin enviar al usuario al login
```

---

## 5. Diseño Técnico y Endpoints

- **Base URL:** `process.env.EXPO_PUBLIC_API_URL || 'http://localhost:5000/api/v1'`
- **Endpoints consumidos:**
  - `GET /health` (raíz del Gateway): verificación de conectividad en cabecera.
  - `POST /api/v1/auth/login`: inicia sesión con `{ identificacion, clave }` → `{ requiereMfa, accessToken, expiraEn, refreshToken, tokenDesafio, roles }`.
  - `POST /api/v1/auth/mfa/verificar`: verifica `{ tokenDesafio, codigo }` → emite sesión completa.
  - `POST /api/v1/auth/mfa/activar` y `POST /api/v1/auth/mfa/confirmar`: activa y confirma TOTP (`204 NoContent`).
  - `POST /api/v1/auth/renovar`: rota `{ refreshToken }` → `{ accessToken, expiraEn, refreshToken, roles }`.
  - `POST /api/v1/auth/cerrar-sesion`: revoca `{ refreshToken }` (`204 NoContent`).
  - `GET /api/v1/cajeros/denominaciones`: catálogo de billetes y monedas activos.
  - `GET /api/v1/cajeros/sesiones/activa`: sesión abierta del cajero (`200` o `404`).
  - `POST /api/v1/cajeros/sesiones/apertura`: registra apertura con `{ ventanillaId, desglose }` (`201 Created`).
  - `POST /api/v1/auth/token-desarrollo?rol=<ROL>`: solo visible bajo `__DEV__` en entorno `Development`.
  - `GET /api/v1/cajeros/agencias`: devuelve arreglo de `AgenciaDto` (`id`, `codigo`, `nombre`, `direccion`, `telefono`, `ciudad`, `estado`).
- **Rutas y permisos:**
  - `/login` → Público (`LoginScreen`)
  - `/socio` → `ROLE_SOCIO` (`PosicionConsolidadaScreen`)
  - `/cajero` → `ROLE_CAJERO`, `ROLE_SUPERVISOR_CAJA` (`AperturaCajaScreen`)
  - `/admin` (y `/admin/agencias`) → `ROLE_ADMIN`, `ROLE_SUPERADMIN` (`AdminDashboardScreen`)
