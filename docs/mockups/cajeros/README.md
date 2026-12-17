# Mockups · Cajeros y Ventanilla

- **Issue:** [#21 — CRUD de ventanillas](https://github.com/Odman-Arauz/banco_chillo/issues/21)
- **Sistema visual:** [Guía oficial](../guia-de-estilo.md)
- **Formato:** prototipos HTML locales, adaptables a escritorio y móvil
- **Google Stitch:** no se publicó un proyecto externo; los prompts base quedan documentados aquí para reproducir estas vistas en Stitch.

| Pantalla | Prototipo | Alcance |
|---|---|---|
| Ventanillas por agencia | [01-ventanillas.html](01-ventanillas.html) | Lista, filtros y acciones administrativas |
| Apertura de caja | [02-apertura-caja.html](02-apertura-caja.html) | Conteo inicial de billetes y monedas; solo diseño |

## Prompts

### Lista de ventanillas

```text
Diseña una pantalla web responsiva para Banco Chillo, cooperativa ecuatoriana. Usa la guía oficial de docs/mockups/guia-de-estilo.md: primario #1E3A8A, azul oscuro #1E293B, acento #F59E0B, éxito #10B981, error #EF4444, fondo #F8FAFC, texto #0F172A, tipografía Inter y contraste WCAG AA. Vista de administración Cajeros > Ventanillas para AG-001 Agencia Matriz Los Chillos. Encabezado con selector de agencia, botón Nueva ventanilla y búsqueda. Tabla densa con columnas número, tipo, estado, cajero asignado y acciones. Mostrar puestos 01 a 03 y una fila inactiva; acciones editar y desactivar. No inventar asignaciones reales: usar “Sin asignar” y datos de demo. Diseño operativo, sin gráficos decorativos ni tarjetas anidadas.
```

### Apertura de caja

```text
Diseña una pantalla web de apertura de caja para Banco Chillo, escritorio 1440 px y adaptable a móvil. Conserva la guía oficial de docs/mockups/guia-de-estilo.md y el alto contraste WCAG AA. Encabezado con Agencia Matriz Los Chillos, ventanilla 01 y Cajero Demo Uno. Tabla de doce denominaciones USD, separadas por billetes (100, 50, 20, 10, 5, 1) y monedas (1, 0.50, 0.25, 0.10, 0.05, 0.01), con columnas valor, cantidad numérica y subtotal. Total del fondo visible al pie, controles Confirmar apertura y Cancelar. Datos ficticios, jerarquía compacta y sin elementos decorativos que distraigan del conteo.
```