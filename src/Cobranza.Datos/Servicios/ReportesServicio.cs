using Cobranza.Core.Modelos;
using Cobranza.Core.Reglas;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

/// <summary>Un reporte listo para mostrar en pantalla o exportar a Excel/PDF.</summary>
public sealed record Reporte(string Titulo, string Subtitulo, IReadOnlyList<ColumnaReporte> Columnas, IReadOnlyList<object?[]> Filas)
{
    /// <summary>Fila de totales (opcional): suma de las columnas de montos.</summary>
    public object?[]? Totales { get; init; }
}

public sealed record ColumnaReporte(string Titulo, bool EsMonto = false, double Ancho = 1);

public sealed class ReportesServicio(IDbContextFactory<CobranzaDbContext> fabrica)
{
    /// <summary>Cartera: cuánto debe cada cliente, cuánto está vencido y desde cuándo.</summary>
    public async Task<Reporte> CarteraAsync(DateOnly hoy, CancellationToken ct = default)
    {
        var filas = await DeudaPorClienteAsync(hoy, ct);
        var datos = filas.Where(f => f.Saldo > 0).OrderByDescending(f => f.DiasAtraso).ThenBy(f => f.Cliente)
            .Select(f => new object?[]
            {
                f.Cliente, f.Cedula, f.Telefono, f.Barrio, f.Saldo, f.Vencido, f.DiasAtraso,
                Situacion.Nombre(Situacion.DeCliente(f.Saldo, f.PrimerVencimiento, hoy)),
            }).ToList();

        return new Reporte(
            "Cartera de clientes", $"Saldos al {hoy:dd/MM/yyyy}",
            [new("Cliente", Ancho: 2.2), new("C.I."), new("Teléfono", Ancho: 1.2), new("Barrio", Ancho: 1.3),
             new("Saldo", true), new("Vencido", true), new("Días atraso", Ancho: 0.8), new("Situación")],
            datos)
        {
            Totales = ["TOTAL", null, null, null, datos.Sum(f => (long)f[4]!), datos.Sum(f => (long)f[5]!), null, null],
        };
    }

    /// <summary>Antigüedad de la deuda: lo vencido de cada cliente repartido por tramos de atraso.</summary>
    public async Task<Reporte> AntiguedadAsync(DateOnly hoy, CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var cuotas = await db.Cuotas.AsNoTracking()
            .Where(q => q.MontoPagado < q.Monto && q.Factura!.AnuladaEn == null)
            .Select(q => new
            {
                q.Factura!.ClienteId, Cliente = q.Factura.Cliente!.Apellido + ", " + q.Factura.Cliente.Nombre,
                q.Factura.Cliente.Cedula, Saldo = q.Monto - q.MontoPagado, q.Vencimiento,
            })
            .ToListAsync(ct);

        var datos = cuotas.GroupBy(q => new { q.ClienteId, q.Cliente, q.Cedula })
            .Select(g =>
            {
                var tramos = new long[5];
                foreach (var q in g) tramos[Situacion.TramoAtraso(Situacion.DiasAtraso(q.Vencimiento, hoy))] += q.Saldo;
                return new object?[] { g.Key.Cliente, g.Key.Cedula, tramos[0], tramos[1], tramos[2], tramos[3], tramos[4], tramos.Sum() };
            })
            .OrderByDescending(f => (long)f[6]!).ThenByDescending(f => (long)f[5]!).ThenByDescending(f => (long)f[4]!)
            .ToList();

        return new Reporte(
            "Antigüedad de la deuda", $"Al {hoy:dd/MM/yyyy}",
            [new("Cliente", Ancho: 2.2), new("C.I."), new("A vencer", true), new("1 a 30 días", true), new("31 a 60 días", true),
             new("61 a 90 días", true), new("Más de 90", true), new("Total", true)],
            datos)
        {
            Totales = ["TOTAL", null, .. Enumerable.Range(2, 6).Select(i => (object?)datos.Sum(f => (long)f[i]!))],
        };
    }

    /// <summary>Cobranza por día en un período, separada por forma de pago (sin pagos anulados).</summary>
    public async Task<Reporte> CobranzaAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default)
    {
        var inicio = desde.ToDateTime(TimeOnly.MinValue);
        var fin = hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var pagos = await db.Pagos.AsNoTracking()
            .Where(p => p.AnuladoEn == null && p.Fecha >= inicio && p.Fecha < fin)
            .Select(p => new { p.Fecha, p.Monto, p.Metodo })
            .ToListAsync(ct);

        var datos = pagos.GroupBy(p => DateOnly.FromDateTime(p.Fecha)).OrderBy(g => g.Key)
            .Select(g => new object?[]
            {
                g.Key.ToString("dd/MM/yyyy"), g.Count(),
                g.Where(p => p.Metodo == MetodoPago.Efectivo).Sum(p => p.Monto),
                g.Where(p => p.Metodo == MetodoPago.Transferencia).Sum(p => p.Monto),
                g.Where(p => p.Metodo is not (MetodoPago.Efectivo or MetodoPago.Transferencia)).Sum(p => p.Monto),
                g.Sum(p => p.Monto),
            }).ToList();

        return new Reporte(
            "Cobranza del período", $"Del {desde:dd/MM/yyyy} al {hasta:dd/MM/yyyy}",
            [new("Fecha"), new("Pagos", Ancho: 0.6), new("Efectivo", true), new("Transferencia", true), new("Otros", true), new("Total", true)],
            datos)
        {
            Totales = ["TOTAL", datos.Sum(f => (int)f[1]!), .. Enumerable.Range(2, 4).Select(i => (object?)datos.Sum(f => (long)f[i]!))],
        };
    }

    private sealed record DeudaCliente(string Cliente, string Cedula, string Telefono, string Barrio, long Saldo, long Vencido, DateOnly? PrimerVencimiento, int DiasAtraso);

    private async Task<List<DeudaCliente>> DeudaPorClienteAsync(DateOnly hoy, CancellationToken ct)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var filas = await db.Clientes.AsNoTracking()
            .Select(c => new
            {
                Cliente = c.Apellido + ", " + c.Nombre, c.Cedula, c.Telefono, c.Barrio,
                Cuotas = c.Facturas.Where(f => f.AnuladaEn == null).SelectMany(f => f.Cuotas)
                    .Where(q => q.MontoPagado < q.Monto)
                    .Select(q => new { Saldo = q.Monto - q.MontoPagado, q.Vencimiento }).ToList(),
            })
            .ToListAsync(ct);

        return filas.Select(f =>
        {
            DateOnly? primero = f.Cuotas.Count > 0 ? f.Cuotas.Min(q => q.Vencimiento) : null;
            return new DeudaCliente(f.Cliente, f.Cedula, f.Telefono, f.Barrio,
                f.Cuotas.Sum(q => q.Saldo), f.Cuotas.Where(q => q.Vencimiento < hoy).Sum(q => q.Saldo),
                primero, Situacion.DiasAtraso(primero, hoy));
        }).ToList();
    }
}
