# ADR-0008: Librería de Navegación para la PWA Multi-Rol (React Navigation vs. Expo Router)

- **Estado:** Propuesto
- **Fecha:** 2026-11-30
- **Autores:** Frontend PWA (@S0yRai)
- **Decisores:** Tech Lead / Arquitecto de Software

---

## 1. Contexto y Planteamiento del Problema

De acuerdo con el [ADR-0002](./ADR-0002-frontend-react-native-pwa.md), la aplicación de Banco Chillo (`src/apps/pwa-banca`) se construye con Expo / React Native for Web bajo una única base de código para navegadores de escritorio (administradores y cajeros) y dispositivos móviles (socios).

Para el Issue #29 es necesario evolucionar la pantalla inicial estática hacia una aplicación con:
1. Rutas web reales y compartibles (por ejemplo `/login`, `/socio`, `/cajero`, `/admin` y subrutas como `/admin/agencias`).
2. Protección de rutas (*guards*) según sesión activa y rol del usuario (`ROLE_SOCIO`, `ROLE_CAJERO`, `ROLE_SUPERVISOR_CAJA`, `ROLE_ADMIN`, `ROLE_SUPERADMIN`).
3. Redirección automática hacia `/login` cuando no existe token válido o el Gateway responde HTTP `401`.
4. Compatibilidad total con `vercel.json` (rewrites SPA hacia `/index.html`), `jest-expo` y el despliegue web con `expo export --platform web`.

---

## 2. Opciones Consideradas

- **Opción 1: React Navigation (`@react-navigation/native` + `@react-navigation/native-stack`)**
  - **Pros:**
    - Se integra directamente con el punto de entrada existente (`index.ts` → `App.tsx`) y respeta la arquitectura modular por dominio ya definida (`src/features/auth`, `src/features/banca-personal`, `src/features/cajero-ventanilla`, `src/features/admin-portal`).
    - Soporta URLs en la web de forma nativa mediante la propiedad `linking` de `NavigationContainer` (ej. `/login`, `/admin`, `/admin/agencias`), funcionando directamente con el rewrite SPA de `vercel.json`.
    - Permite implementar *guards* por rol mediante componentes envolventes declarativos (`GuardRol`) conectados al estado de Zustand, lo que facilita probarlos de forma aislada y determinista en Jest.
    - Mantiene una sola base de código para Web, Android e iOS.
  - **Contras:**
    - Las rutas y su mapeo a URLs web (`linking.config.screens`) deben declararse manualmente al agregar nuevas pantallas.

- **Opción 2: Expo Router (`expo-router`)**
  - **Pros:**
    - Enrutamiento basado en archivos (directorio `app/`), generando automáticamente URLs web y enlaces profundos.
    - Integración oficial del ecosistema Expo para rutas tipadas.
  - **Contras:**
    - Obliga a cambiar el punto de entrada (`main` en `package.json` a `expo-router/entry`) y reorganizar o duplicar las pantallas de `src/features/` dentro de una carpeta `app/` en la raíz.
    - Introduce acoplamiento con el sistema de archivos en tiempo de bundling (Metro), aumentando la complejidad de configuración en pruebas unitarias de Jest con `jest-expo` para validar *guards* e interceptores.

---

## 3. Decisión

Elegimos **React Navigation (`@react-navigation/native` y `@react-navigation/native-stack`)** con configuración explícita de `linking` para URLs web y un componente `GuardRol` integrado con el store de sesión en Zustand.

Esta opción cumple con soporte de URLs web (`/admin`, `/admin/agencias`, `/cajero`, `/socio`, `/login`), *guards* por rol, única base de código (ADR-0002) y menor fricción sobre la estructura actual de `src/apps/pwa-banca`.

---

## 4. Consecuencias

### Positivas
- Se conserva intacta la estructura por características (`src/features/`) y la configuración existente de Expo Web, Service Worker y `vercel.json`.
- Los *guards* por rol y las redirecciones ante HTTP `401` se prueban directamente con Jest y `@testing-library/react-native` sin mocks complejos de sistema de archivos.
- Experiencia consistente en Web PWA y dispositivos móviles desde un solo código fuente.

### Negativas / Trade-offs
- Cada nueva pantalla o subruta (como `/admin/agencias` o futuras rutas de operaciones de ventanilla) debe registrarse tanto en el navegador (`Stack.Screen`) como en el objeto de configuración `linking`.
- **Mitigación:** Centralizar las rutas, tipos de navegación y configuración `linking` en un único módulo (`src/core/navegacion.tsx`) con validación estricta de TypeScript.
