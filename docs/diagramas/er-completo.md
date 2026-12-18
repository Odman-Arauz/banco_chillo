# Modelo de Datos Completo — Banco Chillo (Semana 5)

Consolidación de los esquemas PostgreSQL siguiendo el [ADR-0007 (Un esquema por microservicio)](../adr/ADR-0007-esquema-por-microservicio.md) y la [Guía 09](../guias/09-base-de-datos-supabase.md):

- Cada microservicio es dueño exclusivo de su esquema (`*_bc`).
- No existen claves foráneas (`FOREIGN KEY`) entre esquemas distintos; las relaciones entre microservicios son **referencias lógicas**.
- Los montos monetarios usan `NUMERIC(14,2)` y las tasas `NUMERIC(7,4)`.
- Las tablas transaccionales y de auditoría son **inmutables (append-only)** mediante triggers que bloquean `UPDATE` y `DELETE`.

---

## 1. Esquema `auth_bc` (Auth — Issue #16 · PR #37)

```mermaid
erDiagram
    roles ||--o{ usuario_roles : "asignado en"
    usuarios ||--o{ usuario_roles : "tiene"
    usuarios ||--o{ refresh_tokens : "posee"
    usuarios ||--o{ intentos_acceso : "registra"

    roles {
        serial id PK
        varchar codigo UK
        varchar nombre
        text descripcion
        timestamptz creado_en
    }

    usuarios {
        uuid id PK
        varchar identificacion UK
        varchar nombres
        varchar apellidos
        varchar correo UK
        varchar telefono
        varchar password_hash
        boolean mfa_habilitado
        varchar mfa_secreto
        varchar estado
        int intentos_fallidos
        timestamptz bloqueado_hasta
        timestamptz ultimo_acceso
        timestamptz creado_en
        timestamptz actualizado_en
    }

    usuario_roles {
        uuid usuario_id PK,FK
        int rol_id PK,FK
    }

    refresh_tokens {
        uuid id PK
        uuid usuario_id FK
        varchar token_hash UK
        timestamptz expira_en
        timestamptz revocado_en
        varchar ip_origen
        text agente_usuario
        timestamptz creado_en
    }

    intentos_acceso {
        bigserial id PK
        uuid usuario_id FK
        varchar identificacion_ingresada
        boolean exitoso
        varchar motivo
        varchar ip_origen
        timestamptz creado_en
    }
```

- **Inmutabilidad:** `auth_bc.intentos_acceso` bloquea `UPDATE` y `DELETE` con `trg_intentos_acceso_inmutables`.
- **Seguridad:** Row Level Security (RLS) habilitado sin políticas en las 5 tablas (`database/schema/01-auth/02-auth-rls.sql`) para denegar acceso por Data API pública de Supabase.

---

## 2. Esquema `cuentas_bc` (Cuentas — Issue #26 · PR #42)

```mermaid
erDiagram
    socios ||--o{ cuentas : "posee"
    tipos_cuenta ||--o{ cuentas : "clasifica"
    cuentas ||--o{ movimientos : "registra"

    socios {
        uuid id PK
        varchar identificacion UK
        varchar nombres
        varchar apellidos
        varchar correo
        varchar telefono
        date fecha_nacimiento
        uuid usuario_id UK
        varchar estado
        timestamptz creado_en
        timestamptz actualizado_en
    }

    tipos_cuenta {
        serial id PK
        varchar codigo UK
        varchar nombre
        numeric tasa_interes_anual
    }

    cuentas {
        uuid id PK
        varchar numero UK
        uuid socio_id FK
        int tipo_cuenta_id FK
        numeric saldo_disponible
        numeric saldo_contable
        varchar estado
        timestamptz fecha_apertura
        int version
    }

    movimientos {
        uuid id PK
        uuid cuenta_id FK
        varchar tipo
        numeric monto
        numeric saldo_resultante
        varchar referencia
        varchar origen
        uuid id_operacion_origen
        timestamptz creado_en
    }
```

- **Inmutabilidad:** `cuentas_bc.movimientos` bloquea `UPDATE`, `DELETE` y `TRUNCATE` mediante `trg_movimientos_inmutables` y `trg_movimientos_no_truncate`.

---

## 3. Esquema `transacciones_bc` (Transacciones — Issue #26 · PR #42)

```mermaid
erDiagram
    transferencias {
        uuid id PK
        uuid clave_idempotencia UK
        varchar cuenta_origen
        varchar cuenta_destino
        varchar banco_destino
        varchar tipo
        numeric monto
        varchar concepto
        varchar estado
        varchar motivo_rechazo
        uuid solicitado_por
        timestamptz creado_en
    }

    claves_idempotencia {
        uuid clave PK
        varchar endpoint
        char hash_peticion
        int codigo_respuesta
        jsonb cuerpo_respuesta
        timestamptz creado_en
        timestamptz expira_en
    }
```

- **Inmutabilidad:** `transacciones_bc.transferencias` bloquea `UPDATE`, `DELETE` y `TRUNCATE` mediante `trg_transferencias_inmutables` y `trg_transferencias_no_truncate`.

---

## 4. Esquema `cajeros_bc` (Cajeros — Issues #20 y #22 · PR #71 y PR #39)

```mermaid
erDiagram
    agencias ||--o{ ventanillas : "contiene"
    ventanillas ||--o{ sesiones_caja : "abre"
    ventanillas ||--o{ asignaciones_ventanilla : "asigna"
    sesiones_caja ||--o{ apertura_denominaciones : "desglosa"
    denominaciones ||--o{ apertura_denominaciones : "identifica"
    sesiones_caja ||--o{ operaciones_ventanilla : "registra"

    agencias {
        serial id PK
        varchar codigo UK
        varchar nombre
        text direccion
        varchar telefono
        varchar ciudad
        varchar estado
    }

    ventanillas {
        serial id PK
        int agencia_id FK
        int numero_ventanilla
        varchar tipo
        varchar estado
    }

    asignaciones_ventanilla {
        uuid id PK
        int ventanilla_id FK
        uuid cajero_id
        timestamptz vigente_desde
        timestamptz vigente_hasta
        uuid asignado_por
    }

    sesiones_caja {
        uuid id PK
        int ventanilla_id FK
        uuid cajero_id
        timestamptz fecha_apertura
        timestamptz fecha_cierre
        numeric saldo_inicial
        numeric saldo_final_teorico
        numeric saldo_final_declarado
        numeric diferencia
        varchar estado
        text observaciones
    }

    denominaciones {
        serial id PK
        varchar tipo
        numeric valor
        boolean activa
    }

    apertura_denominaciones {
        bigserial id PK
        uuid sesion_caja_id FK
        int denominacion_id FK
        numeric valor_unitario
        int cantidad
        numeric subtotal
    }

    operaciones_ventanilla {
        uuid id PK
        uuid sesion_caja_id FK
        varchar tipo
        varchar numero_cuenta
        numeric monto
        uuid clave_idempotencia UK
        boolean requiere_autorizacion
        uuid supervisor_id
        varchar referencia
        uuid cajero_id
        timestamptz creado_en
    }

    limites_operacion {
        serial id PK
        varchar rol
        varchar tipo
        numeric monto_maximo
    }
```

- **Inmutabilidad:** `cajeros_bc.operaciones_ventanilla` bloquea `UPDATE` y `DELETE` mediante `trg_operaciones_ventanilla_inmutables`.

---

## 5. Esquema `creditos_bc` (Créditos — Issue #20 · PR #71)

```mermaid
erDiagram
    productos_credito ||--o{ solicitudes_credito : "clasifica"

    productos_credito {
        serial id PK
        varchar codigo UK
        varchar nombre
        numeric tasa_anual
        numeric monto_minimo
        numeric monto_maximo
        int plazo_minimo_meses
        int plazo_maximo_meses
        boolean activo
    }

    solicitudes_credito {
        uuid id PK
        uuid socio_id
        int producto_id FK
        numeric monto
        int plazo_meses
        varchar sistema_amortizacion
        numeric tasa_aplicada
        varchar estado
        timestamptz creado_en
    }
```

- `solicitudes_credito.socio_id` es una **referencia lógica** a `cuentas_bc.socios(id)`: no se crea una FK entre esquemas.
- `solicitudes_credito.producto_id` sí es FK local a `creditos_bc.productos_credito(id)`.
- Los sistemas de amortización admitidos son `FRANCES` y `ALEMAN`; los estados son `SIMULADA`, `SOLICITADA`, `APROBADA` y `RECHAZADA`.

---

## 6. Esquema `auditoria_bc` (Auditoría — Issue #22 · PR #39)

```mermaid
erDiagram
    bitacora_operaciones {
        bigserial id PK
        uuid evento_id UK
        varchar tipo_operacion
        uuid usuario_id
        varchar servicio_origen
        jsonb datos_antes
        jsonb datos_despues
        varchar ip_origen
        timestamptz fecha_timestamp
        char hash_anterior
        char hash_integridad
    }
```

- **Inmutabilidad:** `auditoria_bc.bitacora_operaciones` bloquea `UPDATE` y `DELETE` mediante `trg_bitacora_operaciones_inmutable`, además de encadenar `hash_anterior` y `hash_integridad` (SHA-256).

---

## 7. Esquema `notificaciones_bc` (Notificaciones — Base)

```mermaid
erDiagram
    plantillas {
        serial id PK
        varchar codigo UK
        varchar canal
        varchar asunto
        text cuerpo
        boolean activa
        timestamptz creado_en
        timestamptz actualizado_en
    }
```

---

## 8. Referencias Lógicas entre Servicios (Sin FK entre Esquemas)

| Esquema origen | Tabla y columna | Referencia lógica a | Propósito |
|---|---|---|---|
| `cajeros_bc` | `sesiones_caja.cajero_id` | `auth_bc.usuarios(id)` | Identificar al cajero que abre la sesión de caja |
| `cajeros_bc` | `operaciones_ventanilla.cajero_id` | `auth_bc.usuarios(id)` | Registrar el cajero operador en ventanilla |
| `cajeros_bc` | `operaciones_ventanilla.supervisor_id` | `auth_bc.usuarios(id)` | Registrar al supervisor que autoriza montos altos |
| `cajeros_bc` | `operaciones_ventanilla.numero_cuenta` | `cuentas_bc.cuentas(numero)` | Vincular el depósito o retiro a la cuenta del socio |
| `cajeros_bc` | `limites_operacion.rol` | `auth_bc.roles(codigo)` | Asociar topes operativos por código de rol |
| `cuentas_bc` | `socios.usuario_id` | `auth_bc.usuarios(id)` | Comprobar que el socio consulta solo sus cuentas |
| `cuentas_bc` | `movimientos.id_operacion_origen` | `cajeros_bc.operaciones_ventanilla(id)` / `transacciones_bc.transferencias(id)` | Trazar el origen del asiento contable |
| `transacciones_bc` | `transferencias.cuenta_origen` | `cuentas_bc.cuentas(numero)` | Cuenta debitada en la transferencia |
| `transacciones_bc` | `transferencias.cuenta_destino` | `cuentas_bc.cuentas(numero)` | Cuenta acreditada (transferencia interna) |
| `transacciones_bc` | `transferencias.solicitado_por` | `auth_bc.usuarios(id)` | Usuario que solicita la transferencia |
| `creditos_bc` | `solicitudes_credito.socio_id` | `cuentas_bc.socios(id)` | Socio que solicita o simula el crédito |
| `auditoria_bc` | `bitacora_operaciones.usuario_id` | `auth_bc.usuarios(id)` | Actor responsable del evento auditado |

> **Nota de estado (Semana 5):** Los diagramas reflejan `creditos_bc` y la apertura de caja del PR #71. Las tablas adicionales de notificaciones y el arqueo/cierre se incorporarán cuando se integre el Issue #24.
