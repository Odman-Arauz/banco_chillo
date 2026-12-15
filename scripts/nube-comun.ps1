# Funciones compartidas por verificar-nube.ps1 y aplicar-sql-supabase.ps1. No se ejecuta solo.
# Regla: ninguna función escribe en pantalla el valor de una clave.

$RaizRepo = Split-Path -Parent $PSScriptRoot
$ArchivoNube = Join-Path $RaizRepo '.env.nube.local'

function Read-ConfigNube {
    if (-not (Test-Path $ArchivoNube)) {
        throw 'Falta .env.nube.local. Créalo con: Copy-Item .env.nube.example .env.nube.local'
    }
    git -C $RaizRepo check-ignore -q '.env.nube.local'
    if ($LASTEXITCODE -ne 0) { throw '.env.nube.local NO está ignorado por Git. No continúes: revisa .gitignore.' }

    $config = @{}
    foreach ($linea in Get-Content $ArchivoNube -Encoding UTF8) {
        if ($linea -match '^\s*([A-Z_]+)\s*=\s*(.*?)\s*$') { $config[$Matches[1]] = $Matches[2].Trim('"', "'") }
    }
    return $config
}

# Devuelve los datos de la conexión SIN la clave, o un error claro.
function Test-FormatoConexion([string]$Url) {
    if (-not $Url) { throw 'SUPABASE_DB_URL está vacía en .env.nube.local.' }
    if ($Url -match '\[YOUR-PASSWORD\]|<CLAVE>') { throw 'SUPABASE_DB_URL aún tiene el texto de ejemplo: reemplázalo por la clave real.' }
    if ($Url -notmatch '^postgres(ql)?://(?<u>[^:/@]+):(?<c>[^@/]+)@(?<h>[^:/@?]+):(?<p>\d+)/(?<b>[^?]+)') {
        throw 'SUPABASE_DB_URL no tiene el formato postgresql://usuario:clave@servidor:5432/postgres. Si la clave tiene símbolos, genera otra solo con letras y números.'
    }
    return [pscustomobject]@{
        Usuario = $Matches['u']; Clave = $Matches['c']; Servidor = $Matches['h']; Puerto = $Matches['p']; Base = $Matches['b']
        EsSupabase = ($Matches['h'] -like '*.supabase.com' -or $Matches['h'] -like '*.supabase.co')
    }
}

# Ejecuta un comando sh dentro de un contenedor con psql. Las claves viajan como variables de entorno,
# nunca en la línea de comandos, y se ocultan si aparecen en la salida.
function Invoke-PsqlNube {
    param([hashtable]$Config, [string]$Comando, [switch]$ConScripts)

    $conexion = Test-FormatoConexion $Config['SUPABASE_DB_URL']
    $env:SUPABASE_DB_URL = $Config['SUPABASE_DB_URL']
    $env:CLAVE_DEMO = $Config['CLAVE_DEMO']
    $env:PGSSLMODE = if ($conexion.EsSupabase) { 'require' } else { 'prefer' }
    $env:PGCONNECT_TIMEOUT = '15'
    $argumentos = @('run', '--rm', '-e', 'SUPABASE_DB_URL', '-e', 'CLAVE_DEMO', '-e', 'PGSSLMODE', '-e', 'PGCONNECT_TIMEOUT')
    if ($ConScripts) {
        $argumentos += @('-v', "$(Join-Path $RaizRepo 'database'):/database:ro", '-v', "$(Join-Path $PSScriptRoot 'sql'):/sql:ro")
    }
    $argumentos += @('postgres:16-alpine', 'sh', '-c', "set -f; $Comando")
    $anterior = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'   # PowerShell 5.1 trata la salida de error de docker como excepción
    try {
        $salida = & docker @argumentos 2>&1 | ForEach-Object { "$_" }
        $codigo = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $anterior
        Remove-Item Env:SUPABASE_DB_URL, Env:CLAVE_DEMO, Env:PGSSLMODE, Env:PGCONNECT_TIMEOUT -ErrorAction SilentlyContinue
    }
    $limpia = foreach ($l in $salida) {
        $l = $l.Replace($conexion.Clave, '****')
        if ($Config['CLAVE_DEMO']) { $l = $l.Replace($Config['CLAVE_DEMO'], '****') }
        $l
    }
    return [pscustomobject]@{ Codigo = $codigo; Salida = @($limpia) }
}
