# 10 · Despliegue y CI/CD

Decisión de arquitectura: [ADR-0005](../adr/ADR-0005-estrategia-despliegue-ci-cd.md).

> **Cómo trabajamos:** GitHub Actions compila, prueba y publica imágenes **sin ninguna clave de la nube**.
> Supabase, Render y Vercel se publican **a mano** con la cuenta común: [guía 15](15-nube-manual-cuenta-comun.md).
> Reglas de claves: [guía 16](16-secretos-y-seguridad-devops.md).

## Vista general

```mermaid
flowchart TB
    dev[Tu rama feat/*] -->|git push + PR| pr{Pull Request a develop}
    pr --> ci1[ci-backend.yml<br/>.NET build + xUnit]
    pr --> ci2[ci-servicios-node.yml<br/>lint + node --test + docker build]
    pr --> ci3[ci-frontend-pwa.yml<br/>lint + tsc + jest + expo export]
    pr --> ci4[gitleaks.yml<br/>secretos]
    ci1 & ci2 & ci3 & ci4 -->|todo verde + 1 aprobación| develop[(develop)]
    develop -->|PR de cierre de semana| main[(main)]
    main --> cd[cd-despliegue.yml]
    cd --> ghcr[ghcr.io: imágenes Docker]
    main -.->|a mano| render[Render: Manual Deploy]
    main -.->|a mano| vercel[Vercel: npx vercel --prod]
    tag[tag escritorio-v*] --> cdexe[cd-escritorio.yml] --> release[GitHub Release con el .exe]
    main -.->|a mano: aplicar-sql-supabase.ps1| supabase[(Supabase)]
```

## Pipelines del repositorio (`.github/workflows/`)

| Archivo | Se ejecuta | Qué hace |
|---|---|---|
| `ci-backend.yml` | PR/push a develop y main con cambios .NET | `dotnet restore`, `build`, `test` |
| `ci-servicios-node.yml` | Cambios en servicios Node | `npm ci`, `lint`, `test`, `docker build` |
| `ci-frontend-pwa.yml` | Cambios en la PWA | `npm ci`, `lint`, `typecheck`, `jest`, `expo export` |
| `gitleaks.yml` | Todo PR/push | Bloquea secretos filtrados |
| `cd-despliegue.yml` | Push a `main` o manual | Imagen Docker → ghcr.io. El paso de Render se omite: no hay *Deploy Hooks* en GitHub |
| `cd-escritorio.yml` | Cambios en la app WPF / tag `escritorio-v*` | Publica el `.exe` (artefacto o Release) |
| `db-supabase.yml` | No se usa | Necesitaría la clave de la base en GitHub. Usa `scripts/aplicar-sql-supabase.ps1` |

Ver el estado desde la terminal:

```powershell
gh run list --limit 10
gh run watch                # sigue en vivo la ejecución actual
gh run view --log-failed    # por qué falló
gh workflow run "CD Despliegue Microservicios" --ref main   # ejecutar a mano
```

## Construir y ejecutar imágenes Docker a mano (Parte 15 del práctico)

```powershell
# .NET (el contexto es la RAÍZ del repo porque usa building-blocks)
docker build -f src/services/cajeros/BancoChillo.Cajeros.Api/Dockerfile -t banco-chillo/cajeros .
docker run --rm -p 5002:8080 `
  -e ASPNETCORE_ENVIRONMENT=Development `
  -e "ConnectionStrings__BancoChillo=Host=host.docker.internal;Port=5432;Database=banco_chillo_dev;Username=banco_admin;Password=solo_desarrollo_local" `
  banco-chillo/cajeros
# Probar: http://localhost:5002/health

# Node.js (el contexto es la carpeta del servicio)
docker build -t banco-chillo/notificaciones src/services/notificaciones
docker run --rm -p 5007:8080 --env-file src/services/notificaciones/.env `
  -e DATABASE_URL=postgres://banco_admin:solo_desarrollo_local@host.docker.internal:5432/banco_chillo_dev `
  banco-chillo/notificaciones

docker images | Select-String banco-chillo
```

## Render, Vercel y Supabase

Paso a paso en la [guía 15](15-nube-manual-cuenta-comun.md). Comprueba el resultado con `.\scripts\verificar-nube.ps1`.

## Checklist de la Parte 15 del práctico (por microservicio)

- [ ] `Dockerfile` multi-etapa con usuario sin privilegios
- [ ] `docker build` sin errores (captura)
- [ ] `docker run` y `/health` responde 200 (captura)
- [ ] El servicio aparece en `docker compose --profile apps ps`
- [ ] CI en verde en el PR (captura de GitHub Actions)
