# Colección Postman — Banco Chillo

Colección única del grupo. **Todas** las peticiones pasan por el API Gateway, nunca directo a un microservicio.

- `{{baseUrl}}` = gateway + `/api/v1` (rutas de los microservicios).
- `{{gatewayUrl}}` = gateway sin `/api/v1` (solo para `/health` y `/health/servicios`).
Responsable: @Ronaldtipan (Issue #19).

| Archivo | Para qué sirve |
|---|---|
| `BancoChillo.postman_collection.json` | Requests y pruebas, una carpeta por microservicio |
| `local.postman_environment.json` | `baseUrl = http://localhost:5000/api/v1` (Docker en tu computadora) |
| `render.postman_environment.json` | `baseUrl = https://banco-chillo-gateway.onrender.com/api/v1` |

## 1. Importar

1. Abre Postman → **Import** → arrastra los **tres** archivos de esta carpeta.
2. Arriba a la derecha elige el entorno **Banco Chillo · local**.

## 2. Levantar el sistema

```powershell
docker compose --profile apps up -d --build
.\scripts\verificar-servicios.ps1      # los 8 deben salir [OK]
```

## 3. Ejecutar toda la colección (Collection Runner)

1. Clic derecho en la colección → **Run collection**.
2. Deja el orden como está (las carpetas están numeradas: los requests de crear guardan el id que usan los siguientes).
3. **Run**. Todo debe salir en verde. Toma la captura para el informe.

## 4. Cómo funciona el token

- La colección tiene un *pre-request script* que pide un JWT y lo guarda en la variable `token` (se renueva cada 10 min; en Render el JWT dura 15).
- Con `modoToken = desarrollo` usa `POST {{baseUrl}}/auth/token-desarrollo?rol={{rol}}`. **Solo funciona en local/Docker** (entorno Development).
- Para probar el login real (`POST {{baseUrl}}/auth/login`, recibe `identificacion` y `clave`), en el entorno se pone `modoToken = login` y se llenan `usuarioPrueba` y `clavePrueba` con un **usuario ficticio de las semillas**. Nunca datos reales.
- Para probar con otro rol cambia la variable `rol` (por ejemplo `ROLE_CAJERO`) y borra el valor de las variables de colección `token` y `tokenExpira`.

## 5. Qué prueba cada carpeta

| Carpeta | Pruebas |
|---|---|
| 00 · Gateway | `/health`, health agregado de los 7 servicios, rutas configuradas, 404 en ruta inexistente |
| 01 · Auth | Token de desarrollo, login real del cajero y servicio disponible |
| 02 · Cajeros | CRUD completo de agencias (crea, lee, edita, desactiva) y 401 sin token |
| 03 · Cuentas | Consultar la cuenta demo `2200000001` (requiere PR #72) y servicio disponible |
| 04 · Transacciones · 05 · Créditos | Por ahora, que el servicio responda en el health agregado |
| 06 · Auditoría | Login del auditor, verificar la cadena de hashes y servicio disponible |
| 07 · Notificaciones | CRUD completo de plantillas |
| 90 · Flujo completo del día | Un día de caja de punta a punta (sección 8) |

## 6. Agregar tus requests (cada responsable de módulo)

Comenta en el **Issue #19** con:

```
Carpeta: 03 · Cuentas
Request: POST {{baseUrl}}/cuentas/socios
Rol necesario: ROLE_ADMIN
Body de ejemplo (datos ficticios): { ... }
Respuesta esperada: 201 y el socio creado con su id
```

O, si ya sabes usar Postman: agrega el request dentro de tu carpeta, con al menos `pm.test("201 creado", () => pm.response.to.have.status(201));`,
**Export** → Collection v2.1 → reemplaza `BancoChillo.postman_collection.json` y súbelo en tu PR.

Reglas: siempre `{{baseUrl}}` (nunca `localhost:5003` ni la URL escrita a mano), datos ficticios, sin tokens ni claves pegados en el JSON.

## 7. Usuarios y clave para el login real

Los requests con login real (carpetas 01, 06 y 90) usan los usuarios **ficticios** de `database/seeds/02-auth-usuarios-demo.sql`,
ya cargados en el entorno: `usuarioAdmin`, `usuarioCajero` y `usuarioAuditor`. La clave **no** está en el entorno:
escríbela tú en **`clavePrueba`** (columna *Current value*, que no se exporta). Es la clave demo que indica el comentario
de esa semilla y **solo** sirve en tu Docker; en Render la clave demo es otra (guía 15).

## 8. Carpeta "90 · Flujo completo del día" (Issue #52)

Un día de caja completo, en orden, con el Collection Runner (clic derecho en la carpeta → **Run folder**):

| Paso | Requests | Qué comprueba |
|---|---|---|
| 1 | Login del administrador y del cajero; asignar ventanilla | El cajero queda en la ventanilla `{{ventanillaId}}` (409 si ya estaba asignada) |
| 2 | Denominaciones; abrir caja; sesión activa | Fondo de **720.00** = 5 × 100 + 10 × 20 + 2 × 10 |
| 3 | Saldo; depósito de 100.00; saldo; repetir con la **misma** `Idempotency-Key`; saldo | El saldo sube 100.00 **una sola vez** |
| 4 | Retiro de 50.00; saldo | El saldo queda en +50.00 |
| 5 | Arqueo y cierre; resumen | Conteo 6 × 100 + 8 × 20 + 1 × 10 = **770.00** = 720 + 100 − 50 → `CERRADA_CUADRADA` |
| 6 | Login del auditor; buscar operaciones del cajero; verificar cadena | Aparecen el depósito y el retiro; la bitácora está íntegra |

- El depósito lleva un `X-Correlacion-Id` propio. Para ver la operación en los logs de los tres servicios:
  copia el valor de la variable `correlacionFlujo` y ejecuta
  `docker compose logs gateway cajeros cuentas | Select-String <id>`.
- **Depende de PRs de otros módulos.** Hoy (18/12/2026) en `develop` solo pasan los logins y la verificación de auditoría;
  el resto devuelve 404 hasta que se fusionen: apertura (#76), depósitos y retiros (#78), cuentas (#72),
  arqueo (#48, contrato de spec-0005) y consultas de auditoría (#79). Si un PR cambia su contrato, ajusta aquí el request.

## 9. Errores comunes

| Ves | Causa | Solución |
|---|---|---|
| `502` | El microservicio de esa ruta está caído | `docker compose ps` y `docker compose logs <servicio>` |
| `429` | Más de 100 peticiones/min (o más de 10 logins/min) | Espera 1 minuto |
| `401` en todo | No se obtuvo token | Revisa la consola de Postman (abajo a la izquierda) y que Auth esté arriba |
| `Could not get response` | El gateway no está levantado | `docker compose --profile apps up -d` |
