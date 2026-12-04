# Funciones compartidas por los scripts de instalación.

$ErrorActionPreference = 'Stop'

function Test-Administrador {
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    (New-Object Security.Principal.WindowsPrincipal $id).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

# Si el script no se abrió como administrador, se vuelve a abrir pidiendo permiso (ventana de Windows "¿Permitir cambios?").
function Pedir-Administrador([string]$Script) {
    if (Test-Administrador) { return }
    Write-Host 'Hace falta permiso de administrador. Windows va a preguntar si permite los cambios: elija "Sí".' -ForegroundColor Yellow
    try {
        Start-Process powershell.exe -Verb RunAs -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$Script`"")
    } catch {
        Write-Host ''
        Write-Host 'No se dio el permiso. Pídale a quien tenga la clave de administrador de esta PC que lo haga.' -ForegroundColor Red
        Read-Host 'Presione Enter para cerrar'
    }
    exit
}

function Escribir-Titulo([string]$Texto) {
    Write-Host ''
    Write-Host ('=' * 70) -ForegroundColor Cyan
    Write-Host "  $Texto" -ForegroundColor Cyan
    Write-Host ('=' * 70) -ForegroundColor Cyan
    Write-Host ''
}

function Escribir-Ok([string]$Texto) { Write-Host "  [OK]       $Texto" -ForegroundColor Green }
function Escribir-Aviso([string]$Texto) { Write-Host "  [ATENCION] $Texto" -ForegroundColor Yellow }
function Escribir-Error([string]$Texto) { Write-Host "  [PROBLEMA] $Texto" -ForegroundColor Red }

function Terminar([int]$Codigo = 0) {
    Write-Host ''
    Read-Host 'Presione Enter para cerrar'
    exit $Codigo
}

# Nombre de un grupo de Windows en el idioma de la PC (por ejemplo "BUILTIN\Usuarios" en español).
function Nombre-Grupo([string]$Sid) {
    (New-Object Security.Principal.SecurityIdentifier $Sid).Translate([Security.Principal.NTAccount]).Value
}

$NombreServicioSql = 'MSSQL$SQLEXPRESS'

function Test-SqlInstalado { [bool](Get-Service -Name $NombreServicioSql -ErrorAction SilentlyContinue) }

# Ejecuta una orden en el SQL Server de esta PC (con el usuario de Windows actual).
function Invoke-Sql([string]$Consulta, [string]$Base = 'master', [hashtable]$Parametros = @{}) {
    $conexion = New-Object System.Data.SqlClient.SqlConnection "Server=.\SQLEXPRESS;Database=$Base;Integrated Security=true;Connect Timeout=15"
    $conexion.Open()
    try {
        $orden = $conexion.CreateCommand()
        $orden.CommandText = $Consulta
        foreach ($p in $Parametros.GetEnumerator()) { [void]$orden.Parameters.AddWithValue($p.Key, $p.Value) }
        $orden.ExecuteScalar()
    } finally {
        $conexion.Close()
    }
}
