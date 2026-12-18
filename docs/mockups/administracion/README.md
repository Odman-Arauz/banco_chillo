# Mockups · Administración

- **Módulo:** Administración (dashboard, CRUD de agencias y ventanillas)
- **Responsable:** @Ronaldtipan (Gateway / DevOps) y @S0yRai (Diseño y Frontend PWA)
- **Herramienta:** Google Stitch / Sistema de Diseño HTML-CSS (Web 1440 px y adaptación móvil 390 px)
- **Guía:** [08 · Mockups con Google Stitch](../../guias/08-mockups-google-stitch.md)
- **Identidad visual:** primario `#1E3A8A`, secundario `#0284C7`, acento `#F59E0B`, éxito `#10B981`, error `#EF4444`, fondo `#F8FAFC`; tipografía Inter; bordes de 12 px.

| # | Pantalla | Archivo |
|---|---|---|
| 1 | Dashboard del administrador | [01-dashboard.png](01-dashboard.png) |
| 2 | Gestión de agencias (lista, filtros y desactivar) | [02-agencias.png](02-agencias.png) |
| 3 | Formulario de nueva ventanilla con error de validación | [03-ventanilla.png](03-ventanilla.png) |
| 4 | Layout general por rol (escritorio Admin/Cajero + móvil Socio) | [04-layout-roles-web-movil.png](04-layout-roles-web-movil.png) |
| 5 | Página "Sin conexión" de la PWA (modo offline) | [05-modo-offline.png](05-modo-offline.png) |
| 6 | Estados genéricos (vacío, cargando y error RFC 7807) | [06-estados-genericos.png](06-estados-genericos.png) |

## 1. Dashboard

![Dashboard del administrador](01-dashboard.png)

Prompt usado:

```text
Diseña una pantalla para "Banco Chillo", una cooperativa de ahorro y crédito ecuatoriana.
Estilo: moderno, limpio, confiable, alto contraste (WCAG AA), en español, moneda USD.
Colores: primario #1E3A8A, secundario #0284C7, acento #F59E0B, éxito #10B981, error #EF4444, fondo #F8FAFC.
Tipografía Inter, bordes redondeados de 12 px, iconos lineales.
Usa solo datos ficticios evidentes (ej. "Socio Demo", cuenta ****1234).
Pantalla: Dashboard del administrador, escritorio 1440 px. Menú lateral: Inicio, Agencias, Ventanillas, Usuarios, Auditoría. Arriba 4 tarjetas: agencias activas, ventanillas abiertas hoy, operaciones del día, estado de los servicios (7 de 7 en línea, verde). Abajo una tabla de últimas operaciones por agencia y un gráfico de barras de operaciones por hora.
```

La tarjeta "estado de los servicios" se alimenta de `GET /health/servicios` del gateway (Issue #18).

## 2. Gestión de agencias

![Gestión de agencias](02-agencias.png)

Prompt usado (misma conversación de Stitch):

```text
Pantalla: Gestión de agencias, misma identidad visual y menú lateral. Buscador, filtro Activas/Inactivas y botón primario "Nueva agencia". Tabla con Código (AG-001), Nombre, Ciudad, Teléfono, Estado (etiqueta verde Activa / gris Inactiva) y acciones Editar y Desactivar. Incluye el diálogo de confirmación "¿Desactivar la agencia AG-002?".
```

Endpoints relacionados: `GET/POST/PUT/DELETE /api/v1/cajeros/agencias` (la baja es lógica).

## 3. Nueva ventanilla

![Nueva ventanilla](03-ventanilla.png)

Prompt usado (misma conversación de Stitch):

```text
Pantalla: Formulario "Nueva ventanilla", misma identidad visual. Campos: Agencia (lista desplegable), Número de ventanilla, Tipo (Caja / Servicio al cliente), Cajero asignado, Estado. Muestra un error de validación en "Número de ventanilla: ya existe en esta agencia". Botones "Guardar" y "Cancelar".
```

Endpoint relacionado: CRUD de ventanillas del Issue #21 (Jostin). El error de duplicado corresponde a la respuesta `409`.

## 4. Layout general por rol (Web 1440 px y Móvil 390 px)

![Layout general por rol](04-layout-roles-web-movil.png)

Prompt base para Stitch:

```text
Diseña una pantalla para "Banco Chillo", una cooperativa de ahorro y crédito ecuatoriana.
Estilo: moderno, limpio, confiable, alto contraste (WCAG 2.2 AA), en español, moneda USD.
Colores: primario #1E3A8A, secundario #0284C7, acento #F59E0B, éxito #10B981, error #EF4444, fondo #F8FAFC.
Tipografía Inter, bordes redondeados de 12 px, iconos lineales.
Usa solo datos ficticios evidentes (ej. "Socio Demo", cuenta ****1234).
Pantalla: Layout general por rol. Izquierda (escritorio 1440 px): barra lateral oscura (#1E293B) para Admin y Cajero con accesos Dashboard, Agencias, Ventanillas, Auditoría, Apertura de Caja, Depósito/Retiro y Arqueo; cabecera con indicador "API Gateway en línea". Derecha (móvil 390 px): vista del Socio con saldo en USD y barra de navegación inferior de 4 pestañas (Inicio, Cuentas, Transferir, Perfil). Botones >= 44 px.
```

## 5. Página "Sin conexión" de la PWA (Modo Offline)

![Modo Offline PWA](05-modo-offline.png)

Prompt base para Stitch:

```text
Pantalla: Página "Sin conexión" (Modo Offline) de la PWA Banco Chillo, escritorio 1440 px. Banner superior ámbar (#F59E0B con texto #0F172A) indicando pérdida de red y bloqueo preventivo de operaciones en vivo. Tarjeta principal con icono y título "Sin conexión en este momento" y botones "Reintentar conexión" y "Ver información en caché". Tarjeta lateral con lista de capacidades disponibles en caché (cáscara PWA, guía de agencias) y bloqueadas (transferencias, arqueo).
```

## 6. Estados genéricos (Vacío, Cargando y Error)

![Estados genéricos](06-estados-genericos.png)

Prompt base para Stitch:

```text
Pantalla: Tres estados genéricos lado a lado para Banco Chillo (1440 px). 1) Estado Vacío: icono lineal, título "No hay agencias registradas", descripción y botón primario "+ Nueva agencia". 2) Estado Cargando: 3 tarjetas skeleton loader limpias manteniendo la estructura de la lista. 3) Estado Error RFC 7807: tarjeta con borde rojo (#EF4444), icono de alerta, título "Error 503 · Servicio no disponible" y botones "Reintentar" y "Volver".
```
