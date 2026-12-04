# Paso 1: revisa si esta PC sirve para el sistema. No cambia nada.
. "$PSScriptRoot\comun.ps1"
$ErrorActionPreference = 'Continue'

Escribir-Titulo 'Sistema de Cobranzas - Revisar esta PC'
$problemas = 0

$so = Get-CimInstance Win32_OperatingSystem
$build = [int]$so.BuildNumber
Write-Host "  PC: $env:COMPUTERNAME    Windows: $($so.Caption) (versión $build)"
Write-Host ''

if ($build -ge 14393) { Escribir-Ok 'Versión de Windows compatible (Windows 10 o 11).' }
else { Escribir-Error 'Windows muy viejo: hace falta Windows 10 (2016 o posterior) u 11.'; $problemas++ }

if ([Environment]::Is64BitOperatingSystem) { Escribir-Ok 'Windows de 64 bits.' }
else { Escribir-Error 'Windows de 32 bits: SQL Server necesita 64 bits.'; $problemas++ }

$ramGb = [math]::Round($so.TotalVisibleMemorySize / 1MB, 1)
if ($ramGb -ge 4) { Escribir-Ok "Memoria RAM: $ramGb GB." }
elseif ($ramGb -ge 2) { Escribir-Aviso "Memoria RAM: $ramGb GB. Funciona, pero puede andar lento (se recomiendan 4 GB o más)." }
else { Escribir-Error "Memoria RAM: $ramGb GB. Es muy poca (mínimo 2 GB)."; $problemas++ }

$disco = Get-CimInstance Win32_LogicalDisk -Filter "DeviceID='C:'"
$libreGb = [math]::Round($disco.FreeSpace / 1GB, 1)
if ($libreGb -ge 10) { Escribir-Ok "Espacio libre en el disco C: $libreGb GB." }
else { Escribir-Error "Espacio libre en el disco C: $libreGb GB. Hacen falta al menos 10 GB."; $problemas++ }

$admins = Nombre-Grupo 'S-1-5-32-544'
$esAdmin = [bool](whoami /groups | Select-String -SimpleMatch 'S-1-5-32-544')
if ($esAdmin) { Escribir-Ok "El usuario '$env:USERNAME' es administrador: puede instalar." }
else { Escribir-Aviso "El usuario '$env:USERNAME' NO es administrador. Para instalar hará falta la clave de un usuario administrador de esta PC." }

if (Test-SqlInstalado) { Escribir-Ok 'SQL Server Express ya está instalado en esta PC.' }
else { Write-Host '  [INFO]     SQL Server todavía no está instalado (se instala en el paso 2, solo en la PC principal).' }

if (Test-Path "$env:ProgramFiles\SistemaCobranza\Cobranza.Escritorio.exe") { Write-Host '  [INFO]     El Sistema de Cobranzas ya está instalado (el paso 3 lo actualiza).' }

Write-Host ''
if ($problemas -eq 0) {
    Write-Host '  Esta PC sirve para el sistema.' -ForegroundColor Green
    Write-Host "  Anote el nombre de esta PC: $env:COMPUTERNAME  (si es la principal, las otras PCs lo van a necesitar)."
} else {
    Write-Host "  Hay $problemas problema(s): esta PC no sirve así como está." -ForegroundColor Red
}
Terminar
