# =====================================================================
# Comprueba la nube del grupo: Supabase, Gateway en Render y PWA en Vercel.
# Solo LEE: no cambia nada. No muestra claves, así que su salida se puede pegar en un Issue o en una IA.
#   .\scripts\verificar-nube.ps1                # todo lo que esté configurado en .env.nube.local
#   .\scripts\verificar-nube.ps1 -SoloBase      # solo Supabase
# Requiere Docker encendido. Guía: docs/guias/15-nube-manual-cuenta-comun.md
# =====================================================================
param([switch]$SoloBase)

. (Join-Path $PSScriptRoot 'nube-comun.ps1')
$script:fallas = 0
function Write-Resultado([string]$Estado, [string]$Texto) {
    $color = @{ OK = 'Green'; AVISO = 'Yellow'; FALLA = 'Red' }[$Estado]
    if ($Estado -eq 'FALLA') { $script:fallas++ }
    Write-Host ("[{0,-5}] {1}" -f $Estado, $Texto) -ForegroundColor $color
}

Write-Host "`n=== 1. Archivo de claves ===" -ForegroundColor Cyan
try { $config = Read-ConfigNube } catch { Write-Resultado 'FALLA' $_.Exception.Message; exit 1 }
Write-Resultado 'OK' '.env.nube.local existe y Git lo ignora'

Write-Host "`n=== 2. Base de datos ===" -ForegroundColor Cyan
try {
    $c = Test-FormatoConexion $config['SUPABASE_DB_URL']
    Write-Resultado 'OK' "Formato correcto. Servidor: $($c.Servidor):$($c.Puerto)"
    if (-not $c.EsSupabase) { Write-Resultado 'AVISO' 'El servidor no es de Supabase' }
    elseif ($c.Puerto -ne '5432') { Write-Resultado 'AVISO' 'Usa el Session pooler, puerto 5432 (no el 6543)' }

    $consulta = @'
select 'ESQUEMAS|' || count(*) from pg_namespace where nspname like '%\_bc';
select 'TABLAS|' || count(*) from pg_class k join pg_namespace n on n.oid = k.relnamespace where k.relkind in ('r','p') and n.nspname like '%\_bc';
select 'SIN_RLS|' || count(*) from pg_class k join pg_namespace n on n.oid = k.relnamespace where k.relkind in ('r','p') and not k.relrowsecurity and n.nspname like '%\_bc';
select 'EXPUESTOS|' || coalesce(string_agg(distinct n.nspname, ', '), '') from pg_namespace n cross join pg_roles r where r.rolname in ('anon','authenticated') and n.nspname like '%\_bc' and has_schema_privilege(r.oid, n.oid, 'USAGE');
select 'AUTH|' || coalesce(to_regclass('auth_bc.usuarios')::text, '');
'@
    $sql = ($consulta -replace "\r?\n", ' ').Replace("'", "'\''")
    $r = Invoke-PsqlNube -Config $config -Comando "echo '$sql' | psql `$SUPABASE_DB_URL -X -q -At -v ON_ERROR_STOP=1"
    if ($r.Codigo -ne 0) {
        $texto = $r.Salida -join ' '
        $pista = switch -Regex ($texto) {
            'password authentication failed|SASL' { 'La clave es incorrecta. Cópiala otra vez del gestor del grupo.'; break }
            'Tenant or user not found'            { 'El usuario o la región no coinciden. Copia de nuevo la URI del Session pooler.'; break }
            'could not translate host|Name or service' { 'No se encuentra el servidor. Revisa la dirección; si es correcta, quizá el proyecto está pausado.'; break }
            'timeout|timed out'                   { 'Sin respuesta. Prueba otra red: algunas bloquean el puerto 5432.'; break }
            'docker|daemon|pipe'                  { 'Docker está apagado. Abre Docker Desktop.'; break }
            default                               { 'Busca el mensaje en la guía 15.' }
        }
        Write-Resultado 'FALLA' "No hay conexión. $pista"
        $r.Salida | Select-Object -Last 4 | ForEach-Object { Write-Host "        $_" }
    } else {
        Write-Resultado 'OK' 'Conexión establecida'
        $d = @{}; foreach ($l in $r.Salida) { if ($l -match '^([A-Z_]+)\|(.*)$') { $d[$Matches[1]] = $Matches[2] } }
        $esperados = @(Get-ChildItem (Join-Path $RaizRepo 'database/schema') -Recurse -Filter *.sql | Select-String 'CREATE SCHEMA IF NOT EXISTS (\w+_bc)' | ForEach-Object { $_.Matches[0].Groups[1].Value } | Sort-Object -Unique).Count
        if ([int]$d['ESQUEMAS'] -ge $esperados) { Write-Resultado 'OK' "$($d['ESQUEMAS']) esquemas y $($d['TABLAS']) tablas" }
        else { Write-Resultado 'FALLA' "Hay $($d['ESQUEMAS']) esquemas *_bc de $esperados. Ejecuta scripts\aplicar-sql-supabase.ps1" }
        if ($d['EXPUESTOS']) { Write-Resultado 'FALLA' "La API pública de Supabase puede usar: $($d['EXPUESTOS'])" }
        else { Write-Resultado 'OK' 'Los esquemas no están expuestos a la API pública' }
        if ([int]$d['SIN_RLS'] -gt 0) { Write-Resultado 'AVISO' "$($d['SIN_RLS']) tablas sin Row Level Security (guía 09)" }
        if ($d['AUTH']) {
            $u = Invoke-PsqlNube -Config $config -ConScripts -Comando 'psql $SUPABASE_DB_URL -X -q -At -v ON_ERROR_STOP=1 -f /sql/contar-clave-publica.sql'
            if ($u.Codigo -ne 0) { Write-Resultado 'AVISO' 'No se pudo revisar la clave de los usuarios demo' }
            elseif ([int]($u.Salida | Select-Object -Last 1) -gt 0) { Write-Resultado 'FALLA' 'Hay usuarios con la clave demo publicada en GitHub. Cámbiala con: aplicar-sql-supabase.ps1 -ConDatosDemo' }
            else { Write-Resultado 'OK' 'Ningún usuario tiene la clave demo pública' }
        }
    }
} catch { Write-Resultado 'FALLA' $_.Exception.Message }

if (-not $SoloBase) {
    Write-Host "`n=== 3. Gateway en Render ===" -ForegroundColor Cyan
    $gateway = "$($config['GATEWAY_URL'])".TrimEnd('/')
    $pwa = "$($config['PWA_URL'])".TrimEnd('/')
    if (-not $gateway) { Write-Resultado 'AVISO' 'GATEWAY_URL vacía: se omite' }
    else {
        try {
            # 90 s: en el plan gratuito el servicio tarda en despertar.
            $null = Invoke-WebRequest "$gateway/health" -TimeoutSec 90 -UseBasicParsing -ErrorAction Stop
            Write-Resultado 'OK' 'El Gateway responde'
            $estado = Invoke-RestMethod "$gateway/health/servicios" -TimeoutSec 90 -ErrorAction Stop
            foreach ($s in $estado.servicios.PSObject.Properties) {
                if ($s.Value -eq 'Healthy') { Write-Resultado 'OK' "Servicio $($s.Name)" } else { Write-Resultado 'FALLA' "Servicio $($s.Name): $($s.Value)" }
            }
        } catch { Write-Resultado 'FALLA' "Gateway: $($_.Exception.Message)" }
        if ($gateway -notlike 'https://*') { Write-Resultado 'AVISO' 'El Gateway no usa https' }
        try {
            $null = Invoke-WebRequest "$gateway/api/v1/auth/token-desarrollo?rol=ROLE_SOCIO" -Method Post -TimeoutSec 60 -UseBasicParsing -ErrorAction Stop
            Write-Resultado 'FALLA' 'token-desarrollo está ABIERTO: cualquiera puede ser administrador. ASPNETCORE_ENVIRONMENT debe ser Demo'
        } catch {
            $codigo = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 0 }
            if ($codigo -eq 404) { Write-Resultado 'OK' 'El token de desarrollo está cerrado' }
            else { Write-Resultado 'AVISO' "No se pudo comprobar token-desarrollo (código $codigo)" }
        }
    }

    Write-Host "`n=== 4. PWA en Vercel ===" -ForegroundColor Cyan
    if (-not $pwa) { Write-Resultado 'AVISO' 'PWA_URL vacía: se omite' }
    else {
        try { $null = Invoke-WebRequest $pwa -TimeoutSec 30 -UseBasicParsing -ErrorAction Stop; Write-Resultado 'OK' 'La PWA responde' }
        catch { Write-Resultado 'FALLA' "PWA: $($_.Exception.Message)" }
        if ($gateway) {
            try {
                $cors = Invoke-WebRequest "$gateway/api/v1/auth/login" -Method Options -TimeoutSec 60 -UseBasicParsing -ErrorAction Stop `
                    -Headers @{ Origin = $pwa; 'Access-Control-Request-Method' = 'POST'; 'Access-Control-Request-Headers' = 'content-type' }
                if ("$($cors.Headers['Access-Control-Allow-Origin'])" -eq $pwa) { Write-Resultado 'OK' 'El Gateway acepta peticiones de la PWA (CORS)' }
                else { Write-Resultado 'FALLA' 'CORS: agrega PWA_URL en Cors__Origenes__0 (Render)' }
            } catch { Write-Resultado 'FALLA' "CORS: $($_.Exception.Message)" }
        }
    }
}

Write-Host ''
if ($script:fallas -eq 0) { Write-Host 'Sin fallas.' -ForegroundColor Green; exit 0 }
Write-Host "$($script:fallas) falla(s). Solución de cada una: docs/guias/15-nube-manual-cuenta-comun.md" -ForegroundColor Red
exit 1
