using Cobranza.Core.Modelos;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

public sealed class EmpresaServicio(IDbContextFactory<CobranzaDbContext> fabrica)
{
    public async Task<Empresa> ObtenerAsync(CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        return await db.Empresa.AsNoTracking().FirstOrDefaultAsync(ct) ?? new Empresa();
    }

    public async Task GuardarAsync(Empresa datos, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(datos.Nombre)) throw new ErrorDeNegocio("Escriba el nombre del comercio.");
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var empresa = await db.Empresa.FirstOrDefaultAsync(ct);
        if (empresa is null)
        {
            empresa = new Empresa { Id = 1 };
            db.Empresa.Add(empresa);
        }
        empresa.Nombre = datos.Nombre.Trim();
        empresa.Ruc = string.IsNullOrWhiteSpace(datos.Ruc) ? null : datos.Ruc.Trim();
        empresa.Direccion = string.IsNullOrWhiteSpace(datos.Direccion) ? null : datos.Direccion.Trim();
        empresa.Telefono = string.IsNullOrWhiteSpace(datos.Telefono) ? null : datos.Telefono.Trim();
        empresa.Logo = datos.Logo;
        await db.GuardarAsync("", ct);
    }

    /// <summary>
    /// Copia de seguridad completa de la base. El archivo .bak queda en la carpeta de copias de
    /// SQL Server de la PC principal (SQL Server escribe el archivo, no este programa).
    /// </summary>
    public async Task<string> CopiaDeSeguridadAsync(CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var carpeta = await db.Database
            .SqlQueryRaw<string>("SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(400)) AS [Value]")
            .SingleAsync(ct);
        var nombreBase = db.Database.GetDbConnection().Database;
        var archivo = Path.Combine(carpeta, $"{nombreBase}_{DateTime.Now:yyyy-MM-dd_HHmm}.bak");

        await db.Database.ExecuteSqlRawAsync(
            $"BACKUP DATABASE [{nombreBase.Replace("]", "]]")}] TO DISK = {{0}} WITH INIT, NAME = 'Sistema de Cobranzas'",
            [archivo], ct);
        return archivo;
    }
}
