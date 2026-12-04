using Cobranza.Core.Modelos;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

public static class InicializadorBase
{
    /// <summary>
    /// Crea la base si no existe y aplica las migraciones pendientes (por ejemplo, después de
    /// actualizar el programa). Es seguro correrlo en cada inicio y desde cualquier PC.
    /// </summary>
    public static async Task PrepararAsync(CobranzaDbContext db, CancellationToken ct = default)
    {
        await db.Database.MigrateAsync(ct);

        if (!await db.Empresa.AnyAsync(ct))
        {
            db.Empresa.Add(new Empresa { Id = 1 });
            await db.SaveChangesAsync(ct);
        }
    }
}
