using Cobranza.Core.Modelos;
using Cobranza.Core.Reglas;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

public sealed record TotalPorMetodo(MetodoPago Metodo, int Cantidad, long Total);

public sealed record ResumenCaja(
    DateOnly Dia,
    IReadOnlyList<PagoResumen> Pagos,
    IReadOnlyList<TotalPorMetodo> PorMetodo,
    long Total,
    int CantidadVigentes,
    int CantidadAnulados,
    string? PrimerRecibo,
    string? UltimoRecibo,
    IReadOnlyList<long> RecibosFaltantes);

public sealed record UsuarioOpcion(Guid? Id, string Nombre);

public sealed class CajaServicio(PagosServicio pagos, IDbContextFactory<CobranzaDbContext> fabrica)
{
    /// <summary>Usuarios que pueden haber cobrado, para filtrar el cierre (el primero es "Todos").</summary>
    public async Task<List<UsuarioOpcion>> UsuariosAsync(CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var usuarios = await db.Usuarios.AsNoTracking().OrderBy(u => u.NombreCompleto)
            .Select(u => new UsuarioOpcion(u.Id, u.NombreCompleto)).ToListAsync(ct);
        return [new UsuarioOpcion(null, "Todos los usuarios"), .. usuarios];
    }

    /// <summary>
    /// Resumen de lo cobrado en el día: totales por forma de pago, recibos usados y recibos que faltan
    /// en la numeración del talonario (para controlar que se cargaron todos).
    /// </summary>
    public async Task<ResumenCaja> ResumenAsync(DateOnly dia, Guid? usuarioId, CancellationToken ct = default)
    {
        var lista = await pagos.ListarAsync(dia, dia, ct);
        if (usuarioId is { } id) lista = lista.Where(p => p.UsuarioId == id).ToList();

        var vigentes = lista.Where(p => p.AnuladoEn is null).ToList();
        var porMetodo = vigentes.GroupBy(p => p.Metodo)
            .Select(g => new TotalPorMetodo(g.Key, g.Count(), g.Sum(p => p.Monto)))
            .OrderBy(t => t.Metodo).ToList();

        // Los recibos anulados también gastaron una hoja del talonario: cuentan para buscar huecos.
        var recibos = lista.Select(p => p.Recibo).ToList();
        var numericos = recibos.Select(r => long.TryParse(r, out var n) ? n : (long?)null).OfType<long>().Order().ToList();

        return new ResumenCaja(
            dia, lista, porMetodo, vigentes.Sum(p => p.Monto), vigentes.Count, lista.Count - vigentes.Count,
            numericos.Count > 0 ? numericos[0].ToString() : null,
            numericos.Count > 0 ? numericos[^1].ToString() : null,
            Recibos.Huecos(recibos));
    }
}
