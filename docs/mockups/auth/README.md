# Mockups de Autenticación — Banco Chillo

Pantallas generadas siguiendo la identidad visual definida en [Guía 08 · Mockups con Google Stitch](../../guias/08-mockups-google-stitch.md) y los tokens de `src/apps/pwa-banca/src/shared/design-tokens/colors.ts`:

- **Primario:** `#1E3A8A` · **Secundario:** `#0284C7` · **Acento:** `#F59E0B` · **Éxito:** `#10B981` · **Peligro:** `#EF4444` · **Fondo:** `#F8FAFC`
- **Tipografía:** Inter · **Bordes:** `12px` · **Idioma:** Español · **Moneda:** USD ($)

---

## Pantallas Entregadas

| Pantalla | Archivo | Formato | Descripción |
|---|---|---|---|
| Login (App) | [01-login-app.png](01-login-app.png) | Móvil (App) | Ingreso con cédula ecuatoriana y contraseña |
| Login (Web) | [02-login-web.png](02-login-web.png) | Escritorio (Web) | Portal web institucional con acceso por cédula/RUC |
| Verificación MFA (App) | [03-mfa-app.png](03-mfa-app.png) | Móvil (App) | Código TOTP de 6 dígitos (base para Semana 6) |
| Verificación MFA (Web) | [04-mfa-web.png](04-mfa-web.png) | Escritorio (Web) | Tarjeta de verificación multifactor de 6 dígitos |
| Cuenta Bloqueada (App) | [05-cuenta-bloqueada-app.png](05-cuenta-bloqueada-app.png) | Móvil (App) | Alerta de bloqueo temporal (15 min) tras 3 intentos fallidos |
| Cuenta Bloqueada (Web) | [06-cuenta-bloqueada-web.png](06-cuenta-bloqueada-web.png) | Escritorio (Web) | Notificación de bloqueo temporal con contador y soporte |

---

## Prompts Base Utilizados

> **Prompt base común:**  
> `Diseña una pantalla para "Banco Chillo", una cooperativa de ahorro y crédito ecuatoriana. Estilo: moderno, limpio, confiable, alto contraste (WCAG AA), en español, moneda USD. Colores: primario #1E3A8A, secundario #0284C7, acento #F59E0B, éxito #10B981, error #EF4444, fondo #F8FAFC. Tipografía Inter, bordes redondeados de 12 px, iconos lineales. Usa solo datos ficticios evidentes.`

1. **Login (App / Web):**  
   `Pantalla: Inicio de sesión con campos Cédula de Identidad ("3000000061" / "3000000046") y Contraseña enmascarada con botón primario "Ingresar" / "Iniciar Sesión" y enlace de recuperación.`
2. **MFA 6 dígitos (App / Web):**  
   `Pantalla: Verificación en dos pasos (MFA/TOTP) con 6 casillas individuales para código numérico, indicador de expiración en ámbar (#F59E0B) y botón primario "Verificar Código" / "Confirmar Acceso".`
3. **Cuenta bloqueada (App / Web):**  
   `Pantalla: Alerta de cuenta bloqueada temporalmente por 15 minutos tras 3 intentos fallidos consecutivos, icono de candado rojo (#EF4444), contador de tiempo restante y botón para volver o contactar a agencia.`
