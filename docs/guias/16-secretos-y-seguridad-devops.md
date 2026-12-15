# 16 · Secretos y seguridad DevOps

> El repositorio es **público**. Lo que subes lo puede leer cualquiera en segundos, y **borrarlo después no sirve**: queda en el historial.

## Qué es un secreto y dónde va

| Dato | ¿Secreto? | Dónde se guarda |
|---|---|---|
| Clave de la base, URI de Supabase, cadena Npgsql | **Sí** | Gestor del grupo, variables de Render, tu `.env.nube.local` |
| `Jwt__Secreto` | **Sí**: permite fabricar un token de administrador | Gestor y Render |
| `service_role`, `sb_secret_...`, `sbp_...` de Supabase | **Sí**: se saltan toda la seguridad | No las usamos. No las copies |
| *Deploy Hook* de Render | **Sí** | No lo usamos: el despliegue es manual |
| Clave de la cuenta común, QR y códigos de recuperación | **Sí** | Gestor del grupo |
| Dirección del Gateway y de la PWA | No | Se pueden compartir |
| `solo_desarrollo_local` y la clave demo | No, pero **solo** sirven en tu Docker | Repositorio |

### Nunca los pongas en

Código, `appsettings*.json`, documentación, pruebas, commits, Issues, Pull Requests, capturas, colecciones de Postman, chats o IA.

**Tampoco en GitHub Secrets.** Los despliegues son manuales ([guía 15](15-nube-manual-cuenta-comun.md)) y el CI compila y prueba sin ninguna clave de la nube.

## Tres barreras contra un descuido

| Barrera | Cuándo actúa | Qué hace |
|---|---|---|
| `.gitignore` | `git add` | Ignora `.env*`, `*.key`, `*.pem`, `*.pfx`, `*.kdbx` |
| Gancho `pre-commit` | `git commit` | Bloquea esos archivos y revisa el contenido con Gitleaks |
| `gitleaks.yml` | Pull Request | Falla el CI. **Para entonces la clave ya es pública** |

Activa el gancho en cada clon, porque Git no lo hace solo:

```powershell
git config core.hooksPath .githooks
```

El gancho necesita Docker encendido o Gitleaks instalado. Sin ellos solo revisa los nombres de archivo y lo avisa.

Revisar todo el repositorio a mano:

```powershell
docker run --rm -v "${PWD}:/repo" -w /repo zricethezav/gitleaks:v8.30.1 git --redact -v .
```

Si es un falso positivo, cambia el texto por `<CLAVE>`. No uses `--no-verify`, ni excluyas carpetas en `.gitleaks.toml`.

## Si se filtró una clave

El orden importa: **primero cámbiala, después limpia.**

1. **Cámbiala en los primeros minutos.** Mientras no cambie, sirve a quien la copió.

   | Clave | Dónde se cambia | Actualiza después |
   |---|---|---|
   | Base de datos | Supabase → *Project Settings → Database → Reset database password* | Render, gestor y cada `.env.nube.local` |
   | `Jwt__Secreto` | Genera otro (guía 15, sección 4) | `Jwt__Secreto` y `JWT_SECRETO` en Render. Todos deben iniciar sesión otra vez |
   | Cuenta común | Cambia la clave y cierra las demás sesiones | Gestor |
   | Token de GitHub | GitHub → *Settings → Developer settings* → revocar | Tu computadora |

2. **Avisa** al grupo y al docente: qué clave, dónde estuvo y desde cuándo. No pegues la clave. Avisar rápido no se sanciona; ocultarlo sí es un problema.
3. **Revisa** los registros de Supabase y Render por si alguien la usó.
4. **Quita** la clave del archivo con un commit normal. No reescribas el historial de `develop` o `main`.
5. **Anota** en el Issue qué pasó y cómo se evitará.

## Reglas de DevOps del equipo

- **Todo entra por Pull Request** con revisión y CI en verde. Nadie sube directo a `main` ni a `develop`.
- **Mínimo acceso:** entra a la nube solo para lo que te toca y cierra sesión al terminar.
- **Solo se publica lo que está en `main`**, nunca una rama ni cambios sin confirmar.
- **Entornos separados:** tu Docker usa claves locales; la nube usa otras. Nunca apuntes `appsettings.Development.json` a Supabase.
- **Datos ficticios también en la nube.**
- **Los scripts SQL solo agregan.** No ejecutes `DROP` ni `TRUNCATE` en Supabase.
- **Dependencias:** revisa `dotnet list package --vulnerable --include-transitive` y `npm audit --omit=dev`.
- **Actions de terceros:** no agregues ninguna sin revisión. Un workflow puede leer todo lo que se le entrega.
- **Cambios de integrantes:** si alguien sale del grupo, cambia las claves de la cuenta común.

## Lista antes de cada `git push`

- [ ] Revisé `git diff --staged` línea por línea.
- [ ] No hay claves, direcciones de conexión ni tokens, tampoco en capturas.
- [ ] El gancho está activo: `git config core.hooksPath` imprime `.githooks`.
- [ ] `git status` no muestra ningún archivo `.env`.
