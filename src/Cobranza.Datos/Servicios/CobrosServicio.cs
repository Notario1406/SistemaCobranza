using Cobranza.Core.Reglas;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

public sealed class CobrosServicio(IDbContextFactory<CobranzaDbContext> fabrica)
{
    /// <summary>
    /// Trae de la base las cuotas impagas de facturas vigentes y arma la lista de cobros
    /// con las reglas de <see cref="CobrosDelDia"/>.
    /// </summary>
    public async Task<IReadOnlyList<ClienteACobrar>> ObtenerAsync(DateOnly hoy, int diasAdelante, CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var limite = hoy.AddDays(diasAdelante);

        var filas = await db.Cuotas.AsNoTracking()
            .Where(c => c.MontoPagado < c.Monto && c.Factura!.AnuladaEn == null)
            .Where(c => c.Vencimiento <= limite || c.Promesas.Any())
            .Select(c => new
            {
                c.Id,
                c.FacturaId,
                c.Factura!.ClienteId,
                c.Factura.Cliente!.Apellido,
                c.Factura.Cliente.Nombre,
                c.Factura.Cliente.Cedula,
                c.Factura.Cliente.Telefono,
                c.Factura.Cliente.Barrio,
                c.Factura.Cliente.Ciudad,
                NumeroFactura = c.Factura.Numero,
                c.Numero,
                c.Factura.CantidadCuotas,
                Saldo = c.Monto - c.MontoPagado,
                c.Vencimiento,
                // Vale la última promesa que se cargó para la cuota.
                Promesa = c.Promesas
                    .OrderByDescending(p => p.CreadaEn)
                    .Select(p => new { p.FechaPrometida, p.MontoPrometido })
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);

        var pendientes = filas.Select(f => new CuotaPendiente(
            f.Id, f.ClienteId, $"{f.Apellido}, {f.Nombre}", f.Cedula, f.Telefono, f.Barrio, f.Ciudad,
            f.NumeroFactura, f.Numero, f.CantidadCuotas, f.Saldo, f.Vencimiento,
            f.Promesa?.FechaPrometida, f.Promesa?.MontoPrometido, f.FacturaId));

        return CobrosDelDia.Calcular(pendientes, hoy, diasAdelante);
    }
}
