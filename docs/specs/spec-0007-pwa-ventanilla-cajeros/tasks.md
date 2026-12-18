# Tareas de Ejecución: PWA Login, Navegación por Rol y Consumo del Gateway

- **Especificación:** SPEC-0007 (Issue #29)

---

## Tareas

- [x] **T1:** Redactar `ADR-0008` comparando React Navigation y Expo Router y actualizar `docs/specs/spec-0007-pwa-ventanilla-cajeros/`.
- [x] **T2:** Instalar `zustand` y `@react-navigation/native` + `@react-navigation/native-stack` en `src/apps/pwa-banca`.
- [x] **T3:** Implementar `src/core/sesion.ts` (`leerRoles` + store Zustand con clave `bc_auth_token`).
- [x] **T4:** Actualizar `src/core/api.ts` para interceptar HTTP `401`, ejecutar `cerrarSesion()` y redirigir a `/login`.
- [x] **T5:** Implementar `src/core/navegacion.tsx` con soporte web (`linking` para `/login`, `/socio`, `/cajero`, `/admin`, `/admin/agencias`) y `GuardRol`.
- [x] **T6:** Implementar `CabeceraBancaria.tsx` reutilizando `verificarGateway()`.
- [x] **T7:** Actualizar `LoginScreen.tsx`, `AdminDashboardScreen.tsx`, `AperturaCajaScreen.tsx` (atajos `F2`/`F3`/`F9`), `PosicionConsolidadaScreen.tsx` y `App.tsx`.
- [x] **T8:** Escribir y ejecutar pruebas Jest (`leerRoles`, `GuardRol`, interceptor `401`, lista de agencias).
- [x] **T9:** Validar `npm run lint`, `npm run typecheck`, `npm test` y `npm run build`.
- [ ] **T10:** Verificar despliegue manual en Vercel (`npx vercel --prod` con cuenta común, sin vista previa en PR) y PWA instalable.
