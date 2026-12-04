# Arma la carpeta de instalación para llevar en un pendrive (se ejecuta en la PC de desarrollo).
#
#   powershell -ExecutionPolicy Bypass -File instalacion\armar-carpeta.ps1
#
# Resultado: salida\SistemaCobranza_Instalacion\  (copiar esa carpeta entera al pendrive)
#   - Programa\    el sistema publicado "self-contained": las PCs no necesitan instalar .NET.
#   - SQL_Server\  instalador completo de SQL Server 2022 Express (se descarga una vez y queda guardado).
#   - Herramientas\ y los pasos 1 a 4 con doble clic, más la guía LEEME.
param(
    [switch]$SinSqlServer   # para armar rápido sin descargar SQL Server (solo pruebas)
)
$ErrorActionPreference = 'Stop'

$raiz = Split-Path $PSScriptRoot -Parent
$salida = Join-Path $raiz 'salida'
$carpeta = Join-Path $salida 'SistemaCobranza_Instalacion'
$cache = Join-Path $salida 'descargas'

Write-Host "Armando $carpeta" -ForegroundColor Cyan

# 1) Plantilla: pasos, herramientas y guía.
if (Test-Path $carpeta) { Remove-Item $carpeta -Recurse -Force }
New-Item -ItemType Directory $carpeta | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'plantilla\*') $carpeta -Recurse

# 2) Programa publicado para Windows de 64 bits, con .NET incluido.
Write-Host 'Publicando el programa (Release, win-x64, con .NET incluido)...'
dotnet publish (Join-Path $raiz 'src\Cobranza.Escritorio') -c Release -r win-x64 --self-contained true `
    -p:DebugType=None -p:SatelliteResourceLanguages=es -o (Join-Path $carpeta 'Programa') | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Falló la publicación del programa.' }

# 3) SQL Server 2022 Express completo (sin internet en la tienda).
$sqlDestino = Join-Path $carpeta 'SQL_Server'
New-Item -ItemType Directory $sqlDestino | Out-Null
if (-not $SinSqlServer) {
    $sqlInstalador = Join-Path $cache 'SQLEXPR_x64_ENU.exe'
    if (-not (Test-Path $sqlInstalador)) {
        New-Item -ItemType Directory -Force $cache | Out-Null
        $descargador = Join-Path $cache 'SQL2022-SSEI-Expr.exe'
        Write-Host 'Descargando el descargador oficial de SQL Server 2022 Express (Microsoft)...'
        Invoke-WebRequest 'https://go.microsoft.com/fwlink/p/?linkid=2216019' -OutFile $descargador -UseBasicParsing
        Write-Host 'Descargando el instalador completo (unos 260 MB, puede tardar varios minutos)...'
        $p = Start-Process $descargador -ArgumentList @('/ACTION=Download', "/MEDIAPATH=`"$cache`"", '/MEDIATYPE=Core', '/QUIET') -Wait -PassThru
        if ($p.ExitCode -ne 0 -or -not (Test-Path $sqlInstalador)) { throw "No se pudo descargar SQL Server (código $($p.ExitCode))." }
    }
    Copy-Item $sqlInstalador $sqlDestino
}

$tamanio = (Get-ChildItem $carpeta -Recurse -File | Measure-Object Length -Sum).Sum / 1MB
Write-Host ''
Write-Host ("Listo: {0} ({1:N0} MB). Copie esa carpeta entera al pendrive." -f $carpeta, $tamanio) -ForegroundColor Green
if ($SinSqlServer) { Write-Host 'Atención: se armó SIN el instalador de SQL Server.' -ForegroundColor Yellow }
