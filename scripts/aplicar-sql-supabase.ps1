# =====================================================================
# Aplica A MANO los scripts de database/ en Supabase, desde tu computadora.
#   .\scripts\aplicar-sql-supabase.ps1                  # solo tablas (database/schema)
#   .\scripts\aplicar-sql-supabase.ps1 -ConDatosDemo    # tablas + semillas, y cambia la clave pública de los usuarios demo
# Usa SUPABASE_DB_URL y CLAVE_DEMO de .env.nube.local. Requiere Docker encendido.
# Todo va en UNA transacción: si un script falla, no se aplica nada.
# =====================================================================
param([switch]$ConDatosDemo)

. (Join-Path $PSScriptRoot 'nube-comun.ps1')
try {
    $config = Read-ConfigNube
    $c = Test-FormatoConexion $config['SUPABASE_DB_URL']
} catch { Write-Host $_.Exception.Message -ForegroundColor Red; exit 1 }

if ($ConDatosDemo -and ("$($config['CLAVE_DEMO'])".Length -lt 12 -or $config['CLAVE_DEMO'] -eq 'Demo#2026')) {
    Write-Host 'CLAVE_DEMO debe tener 12 o más caracteres: la clave del repositorio es pública.' -ForegroundColor Red; exit 1
}

$rama = git -C $RaizRepo branch --show-current
Write-Host "`nServidor: $($c.Servidor)" -ForegroundColor Cyan
Write-Host "Rama:     $rama"
Write-Host "Datos:    $(if ($ConDatosDemo) { 'tablas + datos demo con clave nueva' } else { 'solo tablas' })"
if ($rama -notin @('develop', 'main')) { Write-Host 'AVISO: aplica a la nube solo lo que ya está fusionado en develop o main.' -ForegroundColor Yellow }
if ((Read-Host "`nEscribe APLICAR para continuar") -cne 'APLICAR') { Write-Host 'Cancelado. No se cambió nada.'; exit 1 }

$carpetas = if ($ConDatosDemo) { '/database/schema /database/seeds' } else { '/database/schema' }
$comando = "args=; for d in $carpetas; do for f in `$(find `$d -name *.sql | sort); do args=`$args' -f '`$f; done; done; "
if ($ConDatosDemo) { $comando += "args=`$args' -f /sql/cambiar-clave-demo.sql'; " }
$comando += 'psql $SUPABASE_DB_URL -X -q -1 -v ON_ERROR_STOP=1 $args'

$r = Invoke-PsqlNube -Config $config -Comando $comando -ConScripts
$r.Salida | Where-Object { $_ -notmatch 'NOTICE' } | Select-Object -Last 15 | ForEach-Object { Write-Host "  $_" }
if ($r.Codigo -ne 0) { Write-Host "`nFalló. No se aplicó nada. Corrige el primer ERROR y repite." -ForegroundColor Red; exit 1 }
Write-Host "`nListo. Comprueba con: .\scripts\verificar-nube.ps1 -SoloBase" -ForegroundColor Green
