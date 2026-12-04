# Paso 4 (en la PC principal, solo cuando se agrega otra PC): deja que las PCs de la red usen la base.
#  - Abre el firewall para SQL Server, solo para la red local.
#  - Crea (o cambia la clave de) el usuario de SQL "cobranza_red" que usan las PCs adicionales.
. "$PSScriptRoot\comun.ps1"
Pedir-Administrador $PSCommandPath

Escribir-Titulo 'Sistema de Cobranzas - Habilitar PCs adicionales (ejecutar en la PC principal)'

$UsuarioRed = 'cobranza_red'

try {
    if (-not (Test-SqlInstalado)) { throw 'SQL Server no está instalado en esta PC. Este paso se hace en la PC principal.' }
    $base = Invoke-Sql "SELECT DB_ID('Cobranza')"
    if ($base -is [DBNull] -or $null -eq $base) {
        throw 'Todavía no existe la base de datos. Abra primero el Sistema de Cobranzas en esta PC (paso 3) y cree el administrador.'
    }

    Write-Host '  Elija una clave para que las otras PCs se conecten (mínimo 8 caracteres).'
    Write-Host '  Anótela: se escribe UNA vez en cada PC adicional.'
    while ($true) {
        $c1 = Read-Host '  Clave' -AsSecureString
        $c2 = Read-Host '  Repetir la clave' -AsSecureString
        $clave = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($c1))
        $repetida = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($c2))
        if ($clave -ne $repetida) { Escribir-Aviso 'Las claves no coinciden. Pruebe de nuevo.'; continue }
        if ($clave.Length -lt 8) { Escribir-Aviso 'La clave tiene que tener al menos 8 caracteres.'; continue }
        break
    }

    Write-Host ''
    Write-Host '  1/4 Activando el acceso con usuario y clave en SQL Server...'
    if ((Invoke-Sql "SELECT CAST(SERVERPROPERTY('IsIntegratedSecurityOnly') AS int)") -eq 1) {
        Invoke-Sql "EXEC xp_instance_regwrite N'HKEY_LOCAL_MACHINE', N'Software\Microsoft\MSSQLServer\MSSQLServer', N'LoginMode', REG_DWORD, 2" | Out-Null
        Restart-Service -Name $NombreServicioSql -Force
        Start-Sleep -Seconds 5
    }

    Write-Host "  2/4 Creando el usuario '$UsuarioRed'..."
    # La clave va como parámetro y se arma la orden dentro de SQL, para que ningún carácter la rompa.
    Invoke-Sql @"
DECLARE @orden nvarchar(max) =
    CASE WHEN EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'$UsuarioRed')
         THEN N'ALTER LOGIN [$UsuarioRed] WITH PASSWORD = ' + QUOTENAME(@clave, '''') + N', CHECK_POLICY = OFF; ALTER LOGIN [$UsuarioRed] ENABLE;'
         ELSE N'CREATE LOGIN [$UsuarioRed] WITH PASSWORD = ' + QUOTENAME(@clave, '''') + N', CHECK_POLICY = OFF, DEFAULT_DATABASE = [Cobranza];'
    END;
EXEC (@orden);
"@ -Parametros @{ '@clave' = $clave } | Out-Null
    Invoke-Sql @"
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'$UsuarioRed')
    CREATE USER [$UsuarioRed] FOR LOGIN [$UsuarioRed];
ALTER ROLE db_owner ADD MEMBER [$UsuarioRed];
"@ -Base 'Cobranza' | Out-Null

    Write-Host '  3/4 Encendiendo el servicio que anuncia SQL Server en la red...'
    Set-Service -Name 'SQLBrowser' -StartupType Automatic
    Start-Service -Name 'SQLBrowser'

    Write-Host '  4/4 Abriendo el firewall (solo para la red local)...'
    $instancia = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL').SQLEXPRESS
    $binarios = (Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\Microsoft SQL Server\$instancia\Setup").SQLBinRoot
    Get-NetFirewallRule -DisplayName 'Sistema de Cobranzas*' -ErrorAction SilentlyContinue | Remove-NetFirewallRule
    New-NetFirewallRule -DisplayName 'Sistema de Cobranzas - SQL Server' -Direction Inbound -Action Allow `
        -Program (Join-Path $binarios 'sqlservr.exe') -RemoteAddress LocalSubnet -Profile Any | Out-Null
    New-NetFirewallRule -DisplayName 'Sistema de Cobranzas - SQL Browser' -Direction Inbound -Action Allow `
        -Protocol UDP -LocalPort 1434 -RemoteAddress LocalSubnet -Profile Any | Out-Null

    Escribir-Ok 'Listo. Las otras PCs ya pueden conectarse.'
    Write-Host ''
    Write-Host '  En cada PC adicional: instalar el programa (paso 3), abrirlo, elegir'
    Write-Host '  "Esta PC se conecta a la PC principal por la red" y completar:'
    Write-Host "     Nombre de la PC principal:  $env:COMPUTERNAME" -ForegroundColor Cyan
    Write-Host '     Instancia de SQL Server:    SQLEXPRESS' -ForegroundColor Cyan
    Write-Host "     Usuario de SQL Server:      $UsuarioRed" -ForegroundColor Cyan
    Write-Host '     Clave de SQL Server:        la que acaba de elegir' -ForegroundColor Cyan
    Write-Host ''
    Write-Host '  Esta PC (la principal) tiene que estar prendida para que las demás funcionen.'
} catch {
    Escribir-Error $_.Exception.Message
    Terminar 1
}
Terminar
