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
}
