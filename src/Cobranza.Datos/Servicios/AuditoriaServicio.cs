using Cobranza.Core.Modelos;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

/// <summary>Consulta de la auditoría (solo lectura: los registros no se modifican nunca).</summary>
public sealed class AuditoriaServicio(IDbContextFactory<CobranzaDbContext> fabrica)
{
    public const int Maximo = 20_000;

    public async Task<List<RegistroAuditoria>> ListarAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default)
    {
        var inicio = desde.ToDateTime(TimeOnly.MinValue);
        var fin = hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);
        await using var db = await fabrica.CreateDbContextAsync(ct);
        return await db.Auditoria.AsNoTracking()
            .Where(r => r.Fecha >= inicio && r.Fecha < fin)
            .OrderByDescending(r => r.Fecha)
            .Take(Maximo)
            .ToListAsync(ct);
    }
}
