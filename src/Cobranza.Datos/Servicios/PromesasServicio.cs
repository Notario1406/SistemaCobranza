using Cobranza.Core.Formato;
using Cobranza.Core.Modelos;
using Cobranza.Core.Reglas;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

public sealed record PromesaResumen(
    Guid Id, Guid ClienteId, string Cliente, string Telefono, string Factura, string Cuota, DateOnly FechaPrometida,
    long? Monto, string? Nota, string CreadaPor, DateTime CreadaEn, EstadoPromesa Estado);

public sealed record CuotaParaPromesa(Guid CuotaId, string Texto);

public sealed class PromesasServicio(IDbContextFactory<CobranzaDbContext> fabrica, Auditor auditor)
{
    public async Task<List<PromesaResumen>> ListarAsync(DateOnly hoy, CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var filas = await db.Promesas.AsNoTracking()
            .Where(p => p.Cuota!.Factura!.AnuladaEn == null)
            .OrderByDescending(p => p.FechaPrometida)
            .Select(p => new
            {
                p.Id, p.Cuota!.Factura!.ClienteId,
                Cliente = p.Cuota.Factura.Cliente!.Apellido + ", " + p.Cuota.Factura.Cliente.Nombre,
                p.Cuota.Factura.Cliente.Telefono, Factura = p.Cuota.Factura.Numero,
                p.Cuota.Numero, p.Cuota.Factura.CantidadCuotas, p.FechaPrometida, p.MontoPrometido, p.Nota, p.CreadaPor, p.CreadaEn,
                Pagada = p.Cuota.MontoPagado >= p.Cuota.Monto,
            })
            .ToListAsync(ct);

        return filas.Select(p => new PromesaResumen(
            p.Id, p.ClienteId, p.Cliente, p.Telefono, p.Factura, $"{p.Numero} de {p.CantidadCuotas}", p.FechaPrometida,
            p.MontoPrometido, p.Nota, p.CreadaPor, p.CreadaEn, Promesas.Estado(p.FechaPrometida, p.Pagada, hoy))).ToList();
    }

    /// <summary>Cuotas impagas del cliente, para elegir sobre cuál promete pagar.</summary>
    public async Task<List<CuotaParaPromesa>> CuotasImpagasAsync(Guid clienteId, CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var cuotas = await db.Cuotas.AsNoTracking()
            .Where(q => q.Factura!.ClienteId == clienteId && q.Factura.AnuladaEn == null && q.MontoPagado < q.Monto)
            .OrderBy(q => q.Vencimiento)
            .Select(q => new { q.Id, q.Numero, q.Factura!.CantidadCuotas, Factura = q.Factura.Numero, q.Vencimiento, Saldo = q.Monto - q.MontoPagado })
            .ToListAsync(ct);
        return cuotas.Select(q => new CuotaParaPromesa(q.Id,
            $"Fact. {q.Factura} · cuota {q.Numero} de {q.CantidadCuotas} · vence {q.Vencimiento:dd/MM/yyyy} · saldo {Core.Formato.Moneda.Gs(q.Saldo)}")).ToList();
    }

    public async Task CrearAsync(Guid cuotaId, DateOnly fecha, long? monto, string? nota, string usuario, DateOnly hoy, CancellationToken ct = default)
    {
        if (fecha < hoy) throw new ErrorDeNegocio("La fecha prometida no puede ser anterior a hoy.");
        if (monto is <= 0) throw new ErrorDeNegocio("El monto prometido tiene que ser mayor a cero.");

        await using var db = await fabrica.CreateDbContextAsync(ct);
        var cuota = await db.Cuotas.Include(q => q.Factura).ThenInclude(f => f!.Cliente)
                        .FirstOrDefaultAsync(q => q.Id == cuotaId, ct) ?? throw new ErrorDeNegocio("La cuota no existe.");
        if (cuota.EstaPagada) throw new ErrorDeNegocio("Esa cuota ya está pagada.");

        db.Promesas.Add(new Promesa
        {
            CuotaId = cuotaId,
            FechaPrometida = fecha,
            MontoPrometido = monto,
            Nota = string.IsNullOrWhiteSpace(nota) ? null : nota.Trim(),
            CreadaEn = DateTime.Now,
            CreadaPor = usuario,
        });
        var factura = cuota.Factura!;
        auditor.Registrar(db, AccionAuditoria.PromesaCreada,
            $"{factura.Cliente!.NombreCompleto} · factura {factura.Numero} cuota {cuota.Numero} · pagará el {fecha:dd/MM/yyyy}" +
            (monto is { } m ? $" · {Moneda.Gs(m)}" : "") + (string.IsNullOrWhiteSpace(nota) ? "" : $" · {nota.Trim()}"),
            factura.ClienteId);
        await db.GuardarAsync("", ct);
    }
}
