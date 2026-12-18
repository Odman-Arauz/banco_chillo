# Plan de Implementación: PWA con Login, Navegación por Rol y Datos del Gateway

- **Especificación:** SPEC-0007 (Issue #29 · Épica #7)
- **ADR:** ADR-0002, ADR-0005, ADR-0008

---

## 1. Arquitectura y Archivos Afectados (`src/apps/pwa-banca`)

- [x] **Documentación:**
  - `docs/adr/ADR-0008-navegacion-pwa.md`: Comparativa React Navigation vs. Expo Router y decisión.
  - `docs/specs/spec-0007-pwa-ventanilla-cajeros/`: `spec.md`, `plan.md`, `tasks.md`.
- [x] **Dependencias:**
  - `zustand`: Estado global de sesión.
  - `@react-navigation/native`, `@react-navigation/native-stack`, `react-native-screens`, `react-native-safe-area-context`: Navegación web y móvil.
- [x] **Núcleo (`src/core/`):**
  - `src/core/sesion.ts`: Función pura `leerRoles(token)` y store Zustand `useSesionStore` (`token`, `roles`, `iniciarSesion`, `cerrarSesion`, `hidratarSesion`).
  - `src/core/api.ts`: Interceptor ante HTTP `401` que ejecuta `cerrarSesion()` y dispara la navegación a `/login`.
  - `src/core/navegacion.tsx`: Configuración de rutas, `linking` web (`/login`, `/socio`, `/cajero`, `/admin`, `/admin/agencias`), `navigationRef` para redirección global desde `api.ts` y componente `GuardRol`.
- [x] **Componentes Compartidos (`src/shared/components/`):**
  - `CabeceraBancaria.tsx`: Muestra marca Banco Chillo, indicador de conexión usando `verificarGateway()`, enlaces de navegación según rol y botón "Cerrar sesión".
- [x] **Pantallas (`src/features/`):**
  - `src/features/auth/LoginScreen.tsx`: Campos visuales (identificación y clave) + selector "Entrar como (desarrollo)" que invoca `POST /auth/token-desarrollo?rol=` e inicia sesión según rol.
  - `src/features/admin-portal/AdminDashboardScreen.tsx`: Consumo de `GET /cajeros/agencias` con estados de carga, error y listado de agencias (`AgenciaDto`).
  - `src/features/cajero-ventanilla/AperturaCajaScreen.tsx`: Atajos de teclado web `F2`, `F3`, `F9` mostrando aviso informativo en pantalla.
  - `src/features/banca-personal/PosicionConsolidadaScreen.tsx`: Integración con la cabecera y diseño institucional.
  - `App.tsx`: Punto de entrada conectando hidratación de sesión y navegador principal.
- [x] **Pruebas Unitarias (`src/**/__tests__/`):**
  - `leerRoles` (claim texto, claim arreglo, token inválido/expirado/malformado).
  - `GuardRol` (sin sesión, rol autorizado, rol no autorizado → "Acceso no autorizado").
  - Interceptor `401` en `apiFetch` (invoca `cerrarSesion()` y limpia token).
  - Render de `AdminDashboardScreen` con `fetch` simulado mostrando agencias.

---

## 2. Estrategia de Verificación

1. `npm run lint` (ESLint Expo sin errores ni advertencias críticas).
2. `npm run typecheck` (`tsc --noEmit` en modo estricto).
3. `npm test` (Jest con `@testing-library/react-native`).
4. `npm run build` (`expo export --platform web` generando `dist/` listo para Vercel).
