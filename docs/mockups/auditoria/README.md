# Mockups — Auditoría Inmutable (Semana 5)

Pantallas diseñadas siguiendo la guía visual de **Banco Chillo** (`docs/guias/08-mockups-google-stitch.md`).

## Identidad visual aplicada
- **Primario:** `#1E3A8A` · **Secundario:** `#0284C7` · **Acento:** `#F59E0B`
- **Éxito:** `#10B981` · **Peligro:** `#EF4444` · **Fondo:** `#F8FAFC`
- **Tipografía:** Inter · **Bordes redondeados:** `12px` · **Idioma:** Español · **Moneda:** USD (`$`)

## Pantallas

### 1. Bitácora de auditoría con filtros y paginación
Archivo: [01-bitacora-auditoria.png](01-bitacora-auditoria.png)

Prompt base utilizado:
```text
Diseña una pantalla para "Banco Chillo", una cooperativa de ahorro y crédito ecuatoriana.
Estilo: moderno, limpio, confiable, alto contraste (WCAG AA), en español, moneda USD.
Colores: primario #1E3A8A, secundario #0284C7, acento #F59E0B, éxito #10B981, error #EF4444, fondo #F8FAFC.
Tipografía Inter, bordes redondeados de 12 px, iconos lineales.
Usa solo datos ficticios evidentes (ej. "cajero.demo1", cuenta ****1234).
Pantalla: Bitácora de Auditoría Inmutable (Web 1440 px). Encabezado con insignia verde
"Cadena íntegra (SHA-256 verificado)". Panel de filtros por Fecha desde, Fecha hasta, Usuario ID
y Tipo de operación (APERTURA_CAJA, DEPOSITO, RETIRO, TRANSFERENCIA, LOGIN), con botones
"Consultar" y "Verificar integridad". Tabla con ID, Fecha UTC, Tipo, Usuario, Servicio,
Hash truncado y enlace "Ver detalle", más barra de paginación al pie.
```

### 2. Detalle "antes / después" de un registro y cadena SHA-256
Archivo: [02-detalle-registro-auditoria.png](02-detalle-registro-auditoria.png)

Prompt base utilizado:
```text
Diseña una pantalla para "Banco Chillo", una cooperativa de ahorro y crédito ecuatoriana.
Estilo: moderno, limpio, confiable, alto contraste (WCAG AA), en español, moneda USD.
Colores: primario #1E3A8A, secundario #0284C7, acento #F59E0B, éxito #10B981, error #EF4444, fondo #F8FAFC.
Tipografía Inter, bordes redondeados de 12 px, iconos lineales.
Usa solo datos ficticios evidentes (ej. "cajero.demo1", cuenta ****1234).
Pantalla: Detalle de Registro de Auditoría Inmutable (Web 1440 px). Metadatos del evento
(Evento ID, Tipo, Servicio origen, Usuario, IP origen, Fecha UTC), dos paneles lado a lado
para "Datos Antes (JSONB)" y "Datos Después (JSONB)" en formato JSON legible, y sección inferior
"Cadena Criptográfica SHA-256" mostrando Hash Anterior, Hash Integridad y estado verificado.
```
