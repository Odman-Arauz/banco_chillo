# 15 · Publicar en la nube a mano, con la cuenta común del grupo

Aquí **ustedes** configuran Supabase, Render y Vercel paso a paso. Nada se publica solo y **ninguna clave de la nube se guarda en GitHub**.
Lee primero la [guía 16 — Secretos y seguridad](16-secretos-y-seguridad-devops.md): el repositorio es **público**.

## 1. Qué cuenta se usa en cada sitio

| Sitio | Cuenta | Por qué |
|---|---|---|
| GitHub | **La personal de cada uno** | Sus términos prohíben que varias personas usen el mismo usuario. Además, así se ve quién hizo cada commit |
| Supabase, Render, Vercel | **La común del grupo** | Todos pueden entrar, revisar y presentar |

### Crear la cuenta común (una vez, los 7 juntos en clase o por videollamada)

1. **Odman** crea un correo nuevo solo para el proyecto. No uses el correo personal de nadie ni pongas nombres o cédulas en él.
2. Crea una cuenta en un **gestor de contraseñas** (por ejemplo Bitwarden) con ese correo. La clave maestra se dicta en persona: no se escribe en ningún chat.
3. Regístrate en Supabase, Render y Vercel con ese correo y una clave distinta para cada uno, generada por el gestor.
4. Activa el **segundo factor** en el correo, el gestor y las tres plataformas. Mientras el QR está en pantalla, **los 7 lo escanean** con su app de autenticación: así todos pueden entrar.
5. Guarda los códigos de recuperación en el gestor. Nunca en una captura.
6. Cada uno comprueba que puede entrar. Después cierra sesión si la computadora es compartida.

> Si una plataforma pide agregar a cada miembro por separado, usa su opción de invitar miembros. Es mejor que compartir la clave.

### Quién hace los cambios

Todos pueden entrar, pero **una sola persona cambia** cada plataforma. Antes de tocar algo, avisa en el Issue.

| Plataforma | Responsable | Suplente | Issue |
|---|---|---|---|
| Supabase | Odman | Mathias | #16 |
| Render | Ronald | Josué | #19, #59 |
| Vercel | S0yRai | Jostin | #29, #64 |

## 2. Preparar tu computadora

```powershell
git checkout develop; git pull
git config core.hooksPath .githooks              # bloquea commits con claves (una vez por clon)
Copy-Item .env.nube.example .env.nube.local      # tu copia privada; Git la ignora
git check-ignore .env.nube.local                 # debe imprimir el nombre del archivo
```

Llena `.env.nube.local` con los valores del gestor. Docker debe estar encendido.

## 3. Supabase

1. **New project** → nombre `banco-chillo`, región *East US*. Genera la clave de la base con **32 letras y números, sin símbolos**: los símbolos rompen la dirección de conexión. Guárdala en el gestor.
2. *Project Settings → Data API → Exposed schemas*: deja solo `public`. Nunca agregues los esquemas `*_bc`.
3. **Connect → Session pooler → URI**, puerto `5432`. Reemplaza `[YOUR-PASSWORD]` por la clave y pégala en `SUPABASE_DB_URL` de `.env.nube.local`.
4. Comprueba la conexión. Con la base vacía debe decir "Conexión establecida" y avisar que faltan los esquemas:
   ```powershell
   .\scripts\verificar-nube.ps1 -SoloBase
   ```
5. Aplica los scripts. `CLAVE_DEMO` reemplaza a la clave de los usuarios demo, porque la del repositorio la conoce cualquiera:
   ```powershell
   .\scripts\aplicar-sql-supabase.ps1 -ConDatosDemo   # primera vez
   .\scripts\aplicar-sql-supabase.ps1                 # cuando solo hay tablas nuevas
   ```
   Pide escribir `APLICAR`. Si un script falla, no se aplica ninguno.
6. Verifica otra vez y mira las tablas en *Table Editor*, con el selector de esquema.

Los proyectos gratuitos se **pausan** si pasan cerca de una semana sin actividad. Entra unos días antes de cada presentación y reactívalo si hace falta.

## 4. Render

Crea los servicios con la cuenta común. No hace falta conectar GitHub, porque el repositorio es público.

1. **Environment Groups → New** → `banco-chillo-compartido`:

   | Variable | Valor |
   |---|---|
   | `ASPNETCORE_ENVIRONMENT` | `Demo` (**nunca** `Development`: abriría el token de desarrollo) |
   | `NODE_ENV` | `production` |
   | `PORT` | `8080` |
   | `Jwt__Secreto` y `JWT_SECRETO` | El **mismo** valor aleatorio en las dos |
   | `ConnectionStrings__BancoChillo` | `Host=<servidor>;Port=5432;Database=postgres;Username=postgres.<ref>;Password=<CLAVE>;SSL Mode=Require;Maximum Pool Size=3` |
   | `DATABASE_URL` | La misma URI de `SUPABASE_DB_URL` |
   | `Cors__Origenes__0` y `CORS_ORIGENES` | La dirección de Vercel, sin barra final |

   Genera el secreto JWT así y guárdalo en el gestor. No uses el de desarrollo, que es público:
   ```powershell
   $b = New-Object byte[] 48; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b) | Set-Clipboard
   ```
2. **New → Web Service → Public Git Repository** → `https://github.com/Odman-Arauz/banco_chillo`, rama `main`, *Docker*, plan *Free*, *Health Check Path* `/health` y el grupo de variables anterior:

   | Nombre | Dockerfile Path | Docker Context |
   |---|---|---|
   | `banco-chillo-auth` | `src/services/auth/BancoChillo.Auth.Api/Dockerfile` | `.` |
   | `banco-chillo-cajeros` | `src/services/cajeros/BancoChillo.Cajeros.Api/Dockerfile` | `.` |
   | `banco-chillo-cuentas` | `src/services/cuentas/BancoChillo.Cuentas.Api/Dockerfile` | `.` |
   | `banco-chillo-transacciones` | `src/services/transacciones/BancoChillo.Transacciones.Api/Dockerfile` | `.` |
   | `banco-chillo-creditos` | `src/services/creditos/BancoChillo.Creditos.Api/Dockerfile` | `.` |
   | `banco-chillo-auditoria` | `src/services/auditoria/BancoChillo.Auditoria.Api/Dockerfile` | `.` |
   | `banco-chillo-notificaciones` | `src/services/notificaciones/Dockerfile` | `src/services/notificaciones` |
   | `banco-chillo-gateway` | `src/gateway/BancoChillo.Gateway/Dockerfile` | `.` |

   Empieza por **Auth** y compruébalo antes de crear los demás. El Gateway va al final.
3. En el Gateway agrega una variable por servicio con su dirección real:
   `ReverseProxy__Clusters__auth__Destinations__d1__Address` = `https://banco-chillo-auth.onrender.com`.
   Repite con `cajeros`, `cuentas`, `transacciones`, `creditos`, `auditoria` y `notificaciones`. Render puede agregar letras al nombre: copia la dirección que muestra.
4. Para publicar una versión nueva: *Manual Deploy → Deploy latest commit*. Así no se necesita ninguna clave en GitHub.
5. Pon la dirección del Gateway en `GATEWAY_URL` y ejecuta `.\scripts\verificar-nube.ps1`.

El plan gratuito duerme los servicios sin uso: la primera respuesta puede tardar cerca de un minuto. Despiértalos antes de presentar.

## 5. Vercel

Se publica desde tu computadora, sin conectar GitHub:

```powershell
cd src/apps/pwa-banca
npx vercel login                                         # cuenta común
npx vercel link                                          # crea el proyecto banco-chillo
npx vercel env add EXPO_PUBLIC_API_URL production        # https://<gateway>/api/v1
npx vercel --prod
```

- `EXPO_PUBLIC_*` es **visible para cualquiera** en el navegador. Ahí solo va la dirección del Gateway, nunca una clave.
- Copia la dirección final en `PWA_URL`, en las dos variables de CORS de Render, y ejecuta `.\scripts\verificar-nube.ps1`.
- En una computadora compartida, termina con `npx vercel logout`.

## 6. Qué significa cada falla de `verificar-nube.ps1`

| Mensaje | Solución |
|---|---|
| La clave es incorrecta | Copia otra vez la URI. Si cambiaste la clave en Supabase, actualízala también en Render |
| El usuario o la región no coinciden | El usuario es `postgres.<ref>`, no `postgres`. Copia la URI del *Session pooler* |
| No se encuentra el servidor | Proyecto pausado, o usaste la conexión directa, que solo funciona con IPv6 |
| Sin respuesta | Tu red bloquea el puerto 5432. Prueba con los datos del celular |
| Docker está apagado | Abre Docker Desktop y espera a que termine de iniciar |
| Hay N esquemas de M | Ejecuta `aplicar-sql-supabase.ps1` |
| Hay usuarios con la clave demo publicada | Ejecuta `aplicar-sql-supabase.ps1 -ConDatosDemo` |
| La API pública puede usar un esquema | Quítalo de *Exposed schemas* y ejecuta `REVOKE USAGE ON SCHEMA <esquema> FROM anon, authenticated;` |
| `token-desarrollo` está ABIERTO | `ASPNETCORE_ENVIRONMENT` debe ser `Demo` en Auth |
| Servicio X: Unhealthy | Render → servicio → *Logs*. Casi siempre es la conexión o `Jwt__Secreto` |
| CORS | La dirección de Vercel debe ser idéntica, con `https://` y sin barra final |

## 7. Pedir ayuda a la IA sin darle tus claves

La IA puede guiarte, leer errores y proponer comandos. **No necesita ninguna clave para eso.** `verificar-nube.ps1` nunca las muestra, así que puedes pegar su salida completa.

```text
Proyecto Banco Chillo. Lee AGENTS.md y las guías docs/guias/15 y 16.
Ayúdame a configurar [Supabase | Render | Vercel], sección [N] de la guía 15, un paso a la vez.
Espera a que confirme cada paso antes de seguir.

Reglas:
- No me pidas claves, la URI de conexión ni tokens. Usa <CLAVE> como ejemplo.
- No abras ni muestres .env.nube.local. No ejecutes comandos que impriman variables de entorno.
- No guardes claves en archivos del repositorio ni en GitHub Secrets.
- No ejecutes aplicar-sql-supabase.ps1: lo ejecuto yo.
- Para comprobar, pídeme la salida de .\scripts\verificar-nube.ps1 y explícame cada FALLA.
- No propongas desactivar SSL, RLS, CORS ni Gitleaks para "hacer que funcione".

Esta es la salida actual:
[pega la salida de verificar-nube.ps1]
```

Antes de pegar cualquier otra cosa, revisa que no tenga claves. En una captura de Render o Supabase, tápalas **antes** de tomarla.

## 8. Evidencias

- [ ] `verificar-nube.ps1` sin fallas (captura).
- [ ] Tablas en el *Table Editor* y servicios *Live* en Render, sin claves visibles.
- [ ] Cada integrante comenta en #30 que pudo entrar a las tres plataformas.
