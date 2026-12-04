# Paso 2 (solo PC principal): instala SQL Server 2022 Express sin internet, desde el pendrive.
. "$PSScriptRoot\comun.ps1"
Pedir-Administrador $PSCommandPath

Escribir-Titulo 'Sistema de Cobranzas - Instalar SQL Server (PC principal)'

if (Test-SqlInstalado) {
    Escribir-Ok 'SQL Server Express ya está instalado en esta PC. No hace falta hacer nada.'
    Terminar
}

$instalador = Join-Path (Split-Path $PSScriptRoot -Parent) 'SQL_Server\SQLEXPR_x64_ENU.exe'
if (-not (Test-Path $instalador)) {
    Escribir-Error "No se encontró $instalador. La carpeta de instalación está incompleta."
    Terminar 1
}

$temporal = Join-Path $env:TEMP 'SistemaCobranza_SQL'
try {
    Write-Host '  1/3 Descomprimiendo el instalador (1 o 2 minutos)...'
    if (Test-Path $temporal) { Remove-Item $temporal -Recurse -Force }
    $p = Start-Process $instalador -ArgumentList @('/q', "/x:`"$temporal`"") -Wait -PassThru
    if ($p.ExitCode -ne 0 -or -not (Test-Path "$temporal\setup.exe")) { throw "No se pudo descomprimir (código $($p.ExitCode))." }

    # Pueden usar la base: los administradores y los usuarios de Windows de esta PC.
    # Además se activa el acceso con usuario y clave de SQL, que usan las PCs adicionales.
    $admins = Nombre-Grupo 'S-1-5-32-544'
    $usuarios = Nombre-Grupo 'S-1-5-32-545'
    # La clave de "sa" es aleatoria y después se desactiva esa cuenta: nadie la usa.
    $claveSa = -join ((48..57) + (65..90) + (97..122) | Get-Random -Count 24 | ForEach-Object { [char]$_ }) + 'aA1!'

    Write-Host '  2/3 Instalando SQL Server Express (5 a 15 minutos, no cierre esta ventana)...'
    $argumentos = @(
        '/Q', '/ACTION=Install', '/IACCEPTSQLSERVERLICENSETERMS', '/UPDATEENABLED=False',
        '/FEATURES=SQLEngine', '/INSTANCENAME=SQLEXPRESS',
        "/SQLSYSADMINACCOUNTS=`"$admins`" `"$usuarios`"",
        '/SECURITYMODE=SQL', "/SAPWD=`"$claveSa`"",
        '/TCPENABLED=1', '/NPENABLED=0', '/BROWSERSVCSTARTUPTYPE=Automatic'
    )
    $p = Start-Process "$temporal\setup.exe" -ArgumentList $argumentos -Wait -PassThru
    # 3010 = instalado, pero pide reiniciar la PC.
    if ($p.ExitCode -notin 0, 3010) {
        throw "La instalación terminó con el código $($p.ExitCode). El detalle está en C:\Program Files\Microsoft SQL Server\160\Setup Bootstrap\Log\Summary.txt"
    }

    Write-Host '  3/3 Últimos ajustes...'
    Invoke-Sql 'ALTER LOGIN [sa] DISABLE' | Out-Null

    Escribir-Ok 'SQL Server Express quedó instalado.'
    if ($p.ExitCode -eq 3010) { Escribir-Aviso 'Windows pide reiniciar la PC. Reiníciela antes del paso 3.' }
    else { Write-Host '  Siga con el paso 3: "3 - Instalar el programa".' }
} catch {
    Escribir-Error $_.Exception.Message
    Terminar 1
} finally {
    if (Test-Path $temporal) { Remove-Item $temporal -Recurse -Force -ErrorAction SilentlyContinue }
}
Terminar
