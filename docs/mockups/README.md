# Consolidación de Mockups — Banco Chillo (PWA)

> **Épica:** feat: interfaz pwa responsiva en react native para ventanilla y administracion #7  
> **Issue:** #28  
> **Responsable:** @S0yRai (Diseño y Frontend PWA)  
> **Guía de Estilo Oficial:** [guia-de-estilo.md](./guia-de-estilo.md) · [Lámina PNG](./guia-de-estilo.png)  
> **Presentación Grupal (PDF):** [presentacion-semana-5.pdf](./presentacion-semana-5.pdf)  
> **Proyecto en Figma (Prototipo Navegable):** ⏳ pendiente de pegar el enlace público tras conectar los 2 recorridos  
> **Proyecto en Google Stitch:** ⏳ pendiente de pegar el enlace del proyecto en Stitch  

---

## 1. Índice de Pantallas por Módulo

| Módulo | Pantallas Requeridas | Formato | Responsable | Estado | Carpeta de Archivos |
|---|---|---|---|---|---|
| **01 · Guía de Estilo** | Tokens, colores WCAG AA, tipografía, botones, inputs, cards | Lámina PNG + MD | @S0yRai | ✅ Completada | [`guia-de-estilo.md`](./guia-de-estilo.md) · [`guia-de-estilo.png`](./guia-de-estilo.png) |
| **02 · Administración (PWA)** | Layout roles, Dashboard, CRUD Agencias, Ventanillas, Modo Offline, Estados | Web 1440px + Móvil | @Ronaldtipan / @S0yRai | ✅ 6 pantallas completas (Admin + layout por rol + offline + estados) | [`docs/mockups/administracion/`](./administracion/) |
| **03 · Autenticación** | Login, Verificación MFA (6 dígitos), Bloqueo de cuenta | App + Web | @Odman-Arauz | ✅ Entregada | [`docs/mockups/auth/`](./auth/) |
| **04 · Banca Personal (Socio)** | Posición consolidada, Detalle de movimientos, Transferencia (3 pasos) | App (Móvil) | @MathiasAlex2005 | ⏳ Pendiente | `docs/mockups/banca-personal/` |
| **05 · Cajeros y Ventanilla** | Apertura de caja, Depósito/Retiro, Arqueo y cierre inmutable | Web 1440px | @jostin1224jp / @MateoPupiales37 | ⏳ Pendiente | `docs/mockups/cajeros/` |
| **06 · Créditos** | Simulador (francesa/alemana), Tabla de amortización | App + Web | @jostin1224jp | ⏳ Pendiente | `docs/mockups/creditos/` |
| **07 · Auditoría** | Bitácora de eventos con filtros, detalle antes/después con hash | Web | @josuebj72-ai | ✅ Entregada | [`docs/mockups/auditoria/`](./auditoria/) |
| **08 · Notificaciones** | Preferencias push/email/SMS y bandeja de envíos | App + Web | @MateoPupiales37 | ⏳ Pendiente | `docs/mockups/notificaciones/` |

---

## 2. Galería de Pantallas Propias de Administración (PWA)

| Pantalla | Vista / Descripción | Archivo |
|---|---|---|
| **Guía de Estilo** | Lámina visual de tokens WCAG 2.2 AA, tipografía, botones, inputs y arqueo | [`guia-de-estilo.png`](./guia-de-estilo.png) |
| **2.1 Layout General por Rol** | Escritorio 1440 px con sidebar `#1E293B` (Admin/Cajero) + Móvil 390 px con barra inferior (Socio) | [`04-layout-roles-web-movil.png`](./administracion/04-layout-roles-web-movil.png) |
| **2.2 Dashboard de Administración** | KPIs operativos, estado de los 7 servicios, operaciones por hora | [`01-dashboard.png`](./administracion/01-dashboard.png) |
| **2.3 Gestión de Agencias** | Tabla con campos reales de `AgenciaDto`, filtros y confirmación de baja lógica | [`02-agencias.png`](./administracion/02-agencias.png) |
| **2.4 Gestión de Ventanillas** | Formulario nueva ventanilla con estado de validación HTTP `409` | [`03-ventanilla.png`](./administracion/03-ventanilla.png) |
| **2.5 Modo Offline ("Sin Conexión")** | Banner `#F59E0B`, mensaje claro y bloqueo preventivo de operaciones en vivo | [`05-modo-offline.png`](./administracion/05-modo-offline.png) |
| **2.6 Estados Genéricos** | Vacío, Cargando (skeleton) y Error RFC 7807 con recuperación >= 44 px | [`06-estados-genericos.png`](./administracion/06-estados-genericos.png) |

---

## 3. Recorridos del Prototipo Interactivo en Figma

El prototipo tendrá estos dos recorridos (pendiente de publicar el enlace de Figma):

### Recorrido 1: Experiencia del Socio (Móvil)
1. **Inicio de sesión:** Ingreso de identificación y contraseña.
2. **Segundo factor (MFA):** Pantalla de ingreso de código de seguridad de 6 dígitos.
3. **Posición consolidada:** Visualización de cuentas de ahorro, saldo disponible y últimos movimientos.
4. **Transferencia bancaria:** Flujo de 3 pasos (Datos de destino → Monto y concepto → Confirmación y comprobante).

### Recorrido 2: Operatoria del Cajero (Web Escritorio 1440px)
1. **Inicio de sesión de cajero:** Validación de credenciales y asignación a ventanilla.
2. **Apertura de caja:** Conteo inicial de denominaciones (billetes y monedas) y confirmación de monto de apertura.
3. **Operación de depósito:** Registro de depósito en efectivo con desglose y generación de comprobante.
4. **Arqueo y Cierre de jornada:** Comparativa de saldo físico vs. saldo del sistema con indicadores de caja cuadrada (verde) o descuadre (rojo con desglose).
