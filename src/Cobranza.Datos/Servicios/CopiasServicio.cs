using System.Security.AccessControl;
using System.Runtime.Versioning;
using System.Security.Principal;
using Cobranza.Core.Modelos;
using Cobranza.Core.Reglas;
using Cobranza.Datos.Conexion;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

public sealed record ResultadoCopia(string Archivo, long? Bytes, IReadOnlyList<string> Avisos);

/// <summary>
/// Copias de seguridad de la base. SQL Server escribe el archivo .bak; este programa prepara la
/// carpeta, copia el archivo a una carpeta extra (pendrive, OneDrive) y borra las copias viejas.
/// Esas tareas con archivos solo se hacen en la PC principal, que es donde están los archivos.
/// </summary>
public sealed class CopiasServicio(IDbContextFactory<CobranzaDbContext> fabrica, ConfiguracionConexion conexion, Auditor auditor)
{
    /// <summary>Carpeta de las copias, vista desde la PC principal.</summary>
    public static string Carpeta => Path.Combine(ConfiguracionConexion.Carpeta, "Copias");

    private static readonly SemaphoreSlim UnaALaVez = new(1, 1);

    public bool EsPcPrincipal => conexion.EsPcPrincipal;

    /// <summary>True si en esta PC corresponde hacer ahora una copia automática.</summary>
    public async Task<bool> CorrespondeAsync(TimeSpan intervalo, CancellationToken ct = default)
    {
        if (!conexion.EsPcPrincipal) return false;
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var empresa = await db.Empresa.AsNoTracking().FirstOrDefaultAsync(ct);
        return empresa is { CopiasAutomaticas: true } && CopiasDeSeguridad.Corresponde(empresa.UltimaCopiaEn, DateTime.Now, intervalo);
    }

    public async Task<ResultadoCopia> HacerAsync(bool automatica, CancellationToken ct = default)
    {
        await UnaALaVez.WaitAsync(ct);
        try
        {
            return await HacerSinEsperarAsync(automatica, ct);
        }
        finally
        {
            UnaALaVez.Release();
        }
    }

    private async Task<ResultadoCopia> HacerSinEsperarAsync(bool automatica, CancellationToken ct)
    {
        var tipo = automatica ? "automática" : "manual";
        await using var db = await fabrica.CreateDbContextAsync(ct);
        db.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));
        var empresa = await db.Empresa.FirstAsync(ct);
        var nombreBase = db.Database.GetDbConnection().Database;
        var nombreArchivo = CopiasDeSeguridad.NombreArchivo(nombreBase, DateTime.Now);
        var avisos = new List<string>();

        string archivo;
        try
        {
            if (conexion.EsPcPrincipal) await PrepararCarpetaAsync(db, ct);
            archivo = Path.Combine(Carpeta, nombreArchivo);
            try
            {
                await RespaldarAsync(db, nombreBase, archivo, ct);
            }
            catch (SqlException ex) when (ex.Errors.Cast<SqlError>().Any(e => e.Number == 3201))
            {
                // SQL Server no pudo escribir en la carpeta del sistema: se usa su carpeta propia.
                var carpetaSql = await db.Database
                    .SqlQueryRaw<string>("SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(400)) AS [Value]")
                    .SingleAsync(ct);
                archivo = Path.Combine(carpetaSql, nombreArchivo);
                await RespaldarAsync(db, nombreBase, archivo, ct);
                avisos.Add($"Se guardó en la carpeta de SQL Server ({carpetaSql}) porque no se pudo usar {Carpeta}.");
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var mensaje = ex.GetBaseException().Message;
            empresa.UltimoErrorCopia = $"{DateTime.Now:dd/MM/yyyy HH:mm} · No se pudo hacer la copia {tipo}: {mensaje}";
            auditor.Registrar(db, AccionAuditoria.CopiaFallida, $"Copia {tipo} · {mensaje}");
            await db.SaveChangesAsync(CancellationToken.None);
            throw new ErrorDeNegocio($"No se pudo hacer la copia de seguridad.\n\n{mensaje}");
        }

        long? bytes = null;
        if (conexion.EsPcPrincipal)
        {
            try { bytes = new FileInfo(archivo).Length; } catch (IOException) { } catch (UnauthorizedAccessException) { }
            CopiarAExtra(empresa, archivo, avisos);
            BorrarViejas(nombreBase, empresa, avisos);
        }

        empresa.UltimaCopiaEn = DateTime.Now;
        empresa.UltimaCopiaArchivo = archivo;
        empresa.UltimoErrorCopia = avisos.Count == 0 ? null : $"{DateTime.Now:dd/MM/yyyy HH:mm} · " + string.Join(" ", avisos);
        auditor.Registrar(db, AccionAuditoria.CopiaDeSeguridad,
            $"Copia {tipo} · {archivo}" + (bytes is { } b ? $" · {CopiasDeSeguridad.Tamanio(b)}" : "") +
            (avisos.Count > 0 ? " · " + string.Join(" ", avisos) : ""));
        await db.SaveChangesAsync(CancellationToken.None);
        return new ResultadoCopia(archivo, bytes, avisos);
    }

    /// <summary>Guarda cómo se hacen las copias automáticas.</summary>
    public async Task ConfigurarAsync(bool automaticas, int dias, string? carpetaExtra, CancellationToken ct = default)
    {
        if (dias is < 1 or > 3650) throw new ErrorDeNegocio("Los días a guardar tienen que estar entre 1 y 3650.");
        carpetaExtra = string.IsNullOrWhiteSpace(carpetaExtra) ? null : carpetaExtra.Trim();
        if (carpetaExtra is not null && !Path.IsPathFullyQualified(carpetaExtra))
            throw new ErrorDeNegocio("La carpeta extra tiene que ser una ruta completa, por ejemplo E:\\Copias.");

        await using var db = await fabrica.CreateDbContextAsync(ct);
        var empresa = await db.Empresa.FirstAsync(ct);
        empresa.CopiasAutomaticas = automaticas;
        empresa.DiasCopias = dias;
        empresa.CarpetaCopiaExtra = carpetaExtra;
        if (Cambios.Describir(db.Entry(empresa), new Dictionary<string, string>
            {
                [nameof(Empresa.CopiasAutomaticas)] = "Copias automáticas",
                [nameof(Empresa.DiasCopias)] = "Días a guardar",
                [nameof(Empresa.CarpetaCopiaExtra)] = "Carpeta extra",
            }) is { } cambios)
            auditor.Registrar(db, AccionAuditoria.ConfiguracionModificada, "Copias de seguridad · " + cambios);
        await db.SaveChangesAsync(ct);
    }

    private static async Task RespaldarAsync(CobranzaDbContext db, string nombreBase, string archivo, CancellationToken ct)
    {
        // El nombre de la base no puede ir como parámetro en BACKUP: va entre corchetes y escapado.
        // Viene de la configuración del programa, no de lo que escribe el usuario. El archivo sí va como parámetro.
        var orden = "BACKUP DATABASE [" + nombreBase.Replace("]", "]]") + "] TO DISK = {0} WITH INIT, CHECKSUM, NAME = 'Sistema de Cobranzas'";
        await db.Database.ExecuteSqlRawAsync(orden, [archivo], ct);
    }

    /// <summary>
    /// Crea la carpeta y le da permiso de escritura a la cuenta del servicio de SQL Server
    /// (por ejemplo "NT SERVICE\MSSQL$SQLEXPRESS"), que es quien escribe el archivo.
    /// </summary>
    private static async Task PrepararCarpetaAsync(CobranzaDbContext db, CancellationToken ct)
    {
        var carpeta = Directory.CreateDirectory(Carpeta);
        if (!OperatingSystem.IsWindows()) return;
        var servicio = await db.Database.SqlQueryRaw<string>("SELECT CAST(@@SERVICENAME AS nvarchar(200)) AS [Value]").SingleAsync(ct);
        DarPermisoASqlServer(carpeta, servicio);
    }

    [SupportedOSPlatform("windows")]
    private static void DarPermisoASqlServer(DirectoryInfo carpeta, string servicio)
    {
        try
        {
            var cuenta = servicio.Equals("MSSQLSERVER", StringComparison.OrdinalIgnoreCase)
                ? @"NT SERVICE\MSSQLSERVER"
                : $@"NT SERVICE\MSSQL${servicio}";
            var sid = (SecurityIdentifier)new NTAccount(cuenta).Translate(typeof(SecurityIdentifier));

            var permisos = carpeta.GetAccessControl();
            var yaTiene = permisos.GetAccessRules(true, true, typeof(SecurityIdentifier)).OfType<FileSystemAccessRule>()
                .Any(r => r.IdentityReference == sid && r.AccessControlType == AccessControlType.Allow &&
                          r.FileSystemRights.HasFlag(FileSystemRights.Modify));
            if (yaTiene) return;

            permisos.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.Modify,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            carpeta.SetAccessControl(permisos);
        }
        catch (Exception ex) when (ex is IdentityNotMappedException or UnauthorizedAccessException or InvalidOperationException or IOException)
        {
            // Si no se puede dar el permiso, igual se intenta; si falla, se usa la carpeta de SQL Server.
        }
    }

    private static void CopiarAExtra(Empresa empresa, string archivo, List<string> avisos)
    {
        if (empresa.CarpetaCopiaExtra is not { } extra) return;
        try
        {
            Directory.CreateDirectory(extra);
            File.Copy(archivo, Path.Combine(extra, Path.GetFileName(archivo)), overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            avisos.Add($"No se pudo copiar a la carpeta extra {extra} ({ex.Message}). ¿Está conectado el pendrive o disco?");
        }
    }

    private static void BorrarViejas(string nombreBase, Empresa empresa, List<string> avisos)
    {
        foreach (var carpeta in new[] { Carpeta, empresa.CarpetaCopiaExtra }.OfType<string>().Where(Directory.Exists))
        {
            try
            {
                var copias = Directory.GetFiles(carpeta, CopiasDeSeguridad.Patron(nombreBase))
                    .Select(r => (r, File.GetLastWriteTime(r)));
                foreach (var ruta in CopiasDeSeguridad.ABorrar(copias, DateTime.Now, empresa.DiasCopias))
                    File.Delete(ruta);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                avisos.Add($"No se pudieron borrar copias viejas en {carpeta} ({ex.Message}).");
            }
        }
    }
}
