# Paso 3 (todas las PCs): copia el programa a Archivos de programa y crea los accesos directos.
# Sirve también para ACTUALIZAR: reemplaza el programa y no toca los datos (están en SQL Server).
. "$PSScriptRoot\comun.ps1"
Pedir-Administrador $PSCommandPath

Escribir-Titulo 'Sistema de Cobranzas - Instalar o actualizar el programa'

$origen = Join-Path (Split-Path $PSScriptRoot -Parent) 'Programa'
$destino = Join-Path $env:ProgramFiles 'SistemaCobranza'
$exe = Join-Path $destino 'Cobranza.Escritorio.exe'

if (-not (Test-Path "$origen\Cobranza.Escritorio.exe")) {
    Escribir-Error "No se encontró el programa en $origen. La carpeta de instalación está incompleta."
    Terminar 1
}

while (Get-Process -Name 'Cobranza.Escritorio' -ErrorAction SilentlyContinue) {
    Escribir-Aviso 'El Sistema de Cobranzas está abierto. Ciérrelo y presione Enter.'
    Read-Host | Out-Null
}

try {
    Write-Host "  Copiando el programa a $destino ..."
    if (Test-Path $destino) { Remove-Item "$destino\*" -Recurse -Force }
    else { New-Item -ItemType Directory $destino | Out-Null }
    Copy-Item "$origen\*" $destino -Recurse -Force

    # Accesos directos para todos los usuarios: escritorio y menú Inicio.
    $shell = New-Object -ComObject WScript.Shell
    $escritorio = [Environment]::GetFolderPath('CommonDesktopDirectory')
    $menu = Join-Path ([Environment]::GetFolderPath('CommonPrograms')) 'Sistema de Cobranzas'
    New-Item -ItemType Directory -Force $menu | Out-Null

    $accesos = @(
        @{ Ruta = "$escritorio\Sistema de Cobranzas.lnk"; Argumentos = ''; Descripcion = 'Sistema de Cobranzas' },
        @{ Ruta = "$menu\Sistema de Cobranzas.lnk"; Argumentos = ''; Descripcion = 'Sistema de Cobranzas' },
        @{ Ruta = "$menu\Sistema de Cobranzas - Practica (datos inventados).lnk"; Argumentos = '--demo'; Descripcion = 'Modo demostración para practicar: usuario admin, clave admin123' }
    )
    foreach ($a in $accesos) {
        $acceso = $shell.CreateShortcut($a.Ruta)
        $acceso.TargetPath = $exe
        $acceso.Arguments = $a.Argumentos
        $acceso.WorkingDirectory = $destino
        $acceso.Description = $a.Descripcion
        $acceso.Save()
    }

    Escribir-Ok 'Programa instalado. Hay un acceso directo "Sistema de Cobranzas" en el escritorio.'
    Write-Host ''
    Write-Host '  Al abrirlo por primera vez:'
    Write-Host '   - En la PC principal: elegir "Esta PC es la principal (la base de datos está en esta PC)". El programa crea la base de datos'
    Write-Host '     y pide crear el usuario administrador del sistema.'
    Write-Host '   - En una PC adicional: elegir "Esta PC se conecta a la PC principal por la red"'
    Write-Host '     y completar los datos que muestra el paso 4 (en la PC principal).'
    Write-Host '  Para practicar sin tocar datos reales: menú Inicio > Sistema de Cobranzas - Practica.'
} catch {
    Escribir-Error $_.Exception.Message
    Terminar 1
}
Terminar
