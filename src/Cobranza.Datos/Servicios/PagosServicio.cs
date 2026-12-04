using Cobranza.Core.Formato;
using Cobranza.Core.Modelos;
using Cobranza.Core.Reglas;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

public sealed record PagoResumen(
    Guid Id, DateTime Fecha, string Recibo, Guid ClienteId, string Cliente, string Cedula, string Factura,
    long Monto, MetodoPago Metodo, Guid UsuarioId, string Usuario, string Cuotas, DateTime? AnuladoEn, string? AnuladoPor, string? Motivo);

public sealed record FacturaConSaldo(Guid FacturaId, string Numero, long Saldo, long Vencido, IReadOnlyList<CuotaConSaldo> Cuotas)
{
    public string Texto => $"Fact. {Numero} — saldo {Core.Formato.Moneda.Gs(Saldo)}";
}

public sealed record NuevoPago(
    Guid ClienteId, Guid FacturaId, long Monto, MetodoPago Metodo, string NumeroRecibo, DateTime Fecha, string? Observaciones);

public sealed class PagosServicio(IDbContextFactory<CobranzaDbContext> fabrica, Auditor auditor)
{
    public async Task<List<PagoResumen>> ListarAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default)
    {
        var inicio = desde.ToDateTime(TimeOnly.MinValue);
        var fin = hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var pagos = await db.Pagos.AsNoTracking()
            .Where(p => p.Fecha >= inicio && p.Fecha < fin)
            .OrderByDescending(p => p.Fecha)
            .Select(p => new
            {
                p.Id, p.Fecha, p.NumeroRecibo, p.ClienteId, Cliente = p.Cliente!.Apellido + ", " + p.Cliente.Nombre, p.Cliente.Cedula,
                Factura = p.Factura!.Numero, p.Monto, p.Metodo, p.UsuarioId, p.Usuario, p.AnuladoEn, p.AnuladoPor, p.MotivoAnulacion,
                Cuotas = p.Aplicaciones.Select(a => a.Cuota!.Numero).ToList(),
            })
            .ToListAsync(ct);

        return pagos.Select(p => new PagoResumen(
            p.Id, p.Fecha, p.NumeroRecibo, p.ClienteId, p.Cliente, p.Cedula, p.Factura, p.Monto, p.Metodo, p.UsuarioId, p.Usuario,
            string.Join(", ", p.Cuotas.Order()), p.AnuladoEn, p.AnuladoPor, p.MotivoAnulacion)).ToList();
    }

    /// <summary>Facturas vigentes del cliente que todavía deben algo, para el formulario de cobro.</summary>
    public async Task<List<FacturaConSaldo>> FacturasConSaldoAsync(Guid clienteId, DateOnly hoy, CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var facturas = await db.Facturas.AsNoTracking()
            .Where(f => f.ClienteId == clienteId && f.AnuladaEn == null && f.Cuotas.Any(q => q.MontoPagado < q.Monto))
            .OrderBy(f => f.Fecha)
            .Select(f => new
            {
                f.Id, f.Numero,
                Cuotas = f.Cuotas.Where(q => q.MontoPagado < q.Monto).OrderBy(q => q.Numero)
                    .Select(q => new { q.Id, q.Numero, Saldo = q.Monto - q.MontoPagado, q.Vencimiento }).ToList(),
            })
            .ToListAsync(ct);

        return facturas.Select(f => new FacturaConSaldo(
            f.Id, f.Numero,
            f.Cuotas.Sum(q => q.Saldo),
            f.Cuotas.Where(q => q.Vencimiento <= hoy).Sum(q => q.Saldo),
            f.Cuotas.Select(q => new CuotaConSaldo(q.Id, q.Numero, q.Saldo)).ToList())).ToList();
    }

    public async Task<bool> ReciboUsadoAsync(string numero, CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var n = numero.Trim();
        return await db.Pagos.AnyAsync(p => p.NumeroRecibo == n && p.AnuladoEn == null, ct);
    }

    /// <summary>
    /// Registra un cobro: lo reparte entre las cuotas pendientes de la factura (de la más vieja a la
    /// más nueva) y actualiza lo pagado de cada cuota, todo en una sola transacción.
    /// </summary>
    public async Task<Guid> RegistrarAsync(NuevoPago datos, Usuario usuario, CancellationToken ct = default)
    {
        if (datos.Monto <= 0) throw new ErrorDeNegocio("El monto tiene que ser mayor a cero.");
        if (string.IsNullOrWhiteSpace(datos.NumeroRecibo)) throw new ErrorDeNegocio("Escriba el N° de recibo.");
        if (datos.Fecha.Date > DateTime.Today) throw new ErrorDeNegocio("La fecha del pago no puede ser futura.");

        await using var db = await fabrica.CreateDbContextAsync(ct);
        var factura = await db.Facturas.Include(f => f.Cuotas).Include(f => f.Cliente)
                          .FirstOrDefaultAsync(f => f.Id == datos.FacturaId && f.ClienteId == datos.ClienteId, ct)
                      ?? throw new ErrorDeNegocio("La factura no existe.");
        if (factura.EstaAnulada) throw new ErrorDeNegocio("La factura está anulada.");

        IReadOnlyList<AplicacionCuota> aplicaciones;
        try
        {
            aplicaciones = AplicacionPagos.Distribuir(
                factura.Cuotas.Select(q => new CuotaConSaldo(q.Id, q.Numero, q.Saldo)), datos.Monto);
        }
        catch (InvalidOperationException ex)
        {
            throw new ErrorDeNegocio(ex.Message);
        }

        var pago = new Pago
        {
            ClienteId = datos.ClienteId,
            FacturaId = datos.FacturaId,
            Fecha = datos.Fecha,
            Monto = datos.Monto,
            Metodo = datos.Metodo,
            NumeroRecibo = datos.NumeroRecibo.Trim(),
            UsuarioId = usuario.Id,
            Usuario = usuario.NombreCompleto,
            Observaciones = string.IsNullOrWhiteSpace(datos.Observaciones) ? null : datos.Observaciones.Trim(),
        };
        foreach (var a in aplicaciones)
        {
            factura.Cuotas.Single(q => q.Id == a.CuotaId).MontoPagado += a.Monto;
            pago.Aplicaciones.Add(new PagoCuota { CuotaId = a.CuotaId, Monto = a.Monto });
        }

        db.Pagos.Add(pago);
        auditor.Registrar(db, AccionAuditoria.PagoRegistrado,
            $"Recibo {pago.NumeroRecibo} · {factura.Cliente!.NombreCompleto} · factura {factura.Numero} · {Moneda.Gs(pago.Monto)} " +
            $"({pago.Metodo.ToString().ToLowerInvariant()}) · cuota{(aplicaciones.Count > 1 ? "s" : "")} {string.Join(", ", aplicaciones.Select(a => a.Numero))}" +
            (pago.Fecha.Date != DateTime.Today ? $" · fecha del pago {pago.Fecha:dd/MM/yyyy}" : ""),
            pago.ClienteId);
        await db.GuardarAsync($"El recibo N° {pago.NumeroRecibo} ya está usado en otro pago vigente.", ct);
        return pago.Id;
    }

    /// <summary>Anula un pago con motivo: deja de contar y lo cobrado vuelve a quedar pendiente en sus cuotas.</summary>
    public async Task AnularAsync(Guid pagoId, string motivo, string usuario, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(motivo)) throw new ErrorDeNegocio("Escriba el motivo de la anulación.");
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var pago = await db.Pagos.Include(p => p.Aplicaciones).ThenInclude(a => a.Cuota)
                       .Include(p => p.Cliente).Include(p => p.Factura)
                       .FirstOrDefaultAsync(p => p.Id == pagoId, ct)
                   ?? throw new ErrorDeNegocio("El pago no existe.");
        if (pago.EstaAnulado) throw new ErrorDeNegocio("El pago ya está anulado.");

        foreach (var a in pago.Aplicaciones)
            a.Cuota!.MontoPagado -= a.Monto;

        pago.AnuladoEn = DateTime.Now;
        pago.AnuladoPor = usuario;
        pago.MotivoAnulacion = motivo.Trim();
        auditor.Registrar(db, AccionAuditoria.PagoAnulado,
            $"Recibo {pago.NumeroRecibo} del {pago.Fecha:dd/MM/yyyy} · {pago.Cliente!.NombreCompleto} · factura {pago.Factura!.Numero} · " +
            $"{Moneda.Gs(pago.Monto)} · Motivo: {pago.MotivoAnulacion}", pago.ClienteId);
        await db.GuardarAsync("", ct);
    }
}
