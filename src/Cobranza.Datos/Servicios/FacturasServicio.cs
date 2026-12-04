using Cobranza.Core.Formato;
using Cobranza.Core.Modelos;
using Cobranza.Core.Reglas;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

public sealed record FacturaResumen(
    Guid Id, Guid ClienteId, string Cliente, string Cedula, string Numero, DateOnly Fecha, long Total, long Entrega,
    int CantidadCuotas, int CuotasPagadas, Frecuencia Frecuencia, long Saldo, DateTime? AnuladaEn, string? MotivoAnulacion);

public sealed record NuevaFactura(
    Guid ClienteId, string Numero, DateOnly Fecha, long MontoTotal, long EntregaInicial,
    Frecuencia Frecuencia, int CantidadCuotas, DateOnly PrimerVencimiento, string? Observaciones);

public sealed class FacturasServicio(IDbContextFactory<CobranzaDbContext> fabrica, Auditor auditor)
{
    public const int MaximoCuotas = 120;

    public async Task<List<FacturaResumen>> ListarAsync(CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        return await db.Facturas.AsNoTracking()
            .OrderByDescending(f => f.Fecha).ThenByDescending(f => f.Numero)
            .Select(f => new FacturaResumen(
                f.Id, f.ClienteId, f.Cliente!.Apellido + ", " + f.Cliente.Nombre, f.Cliente.Cedula, f.Numero, f.Fecha,
                f.MontoTotal, f.EntregaInicial, f.CantidadCuotas, f.Cuotas.Count(q => q.MontoPagado >= q.Monto), f.Frecuencia,
                f.Cuotas.Sum(q => q.Monto - q.MontoPagado), f.AnuladaEn, f.MotivoAnulacion))
            .ToListAsync(ct);
    }

    /// <summary>Valida los datos de una factura nueva. Lo usa el formulario antes de guardar.</summary>
    public static void Validar(NuevaFactura f)
    {
        if (string.IsNullOrWhiteSpace(f.Numero)) throw new ErrorDeNegocio("Escriba el N° de factura.");
        if (f.MontoTotal <= 0) throw new ErrorDeNegocio("El monto de la factura tiene que ser mayor a cero.");
        if (f.EntregaInicial < 0) throw new ErrorDeNegocio("La entrega inicial no puede ser negativa.");
        if (f.EntregaInicial >= f.MontoTotal) throw new ErrorDeNegocio("La entrega inicial tiene que ser menor al monto de la factura.");
        if (f.CantidadCuotas is < 1 or > MaximoCuotas) throw new ErrorDeNegocio($"La cantidad de cuotas tiene que estar entre 1 y {MaximoCuotas}.");
        if (f.PrimerVencimiento < f.Fecha) throw new ErrorDeNegocio("La primera cuota no puede vencer antes de la fecha de la factura.");
    }

    public async Task<Guid> CrearAsync(NuevaFactura datos, string usuario, CancellationToken ct = default)
    {
        Validar(datos);
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var cliente = await db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == datos.ClienteId, ct)
                      ?? throw new ErrorDeNegocio("El cliente no existe.");

        var factura = new Factura
        {
            ClienteId = datos.ClienteId,
            Numero = datos.Numero.Trim(),
            Fecha = datos.Fecha,
            MontoTotal = datos.MontoTotal,
            EntregaInicial = datos.EntregaInicial,
            Frecuencia = datos.Frecuencia,
            CantidadCuotas = datos.CantidadCuotas,
            Observaciones = string.IsNullOrWhiteSpace(datos.Observaciones) ? null : datos.Observaciones.Trim(),
            CreadaEn = DateTime.Now,
            CreadaPor = usuario,
        };
        foreach (var c in PlanCuotas.Generar(factura.MontoFinanciado, datos.CantidadCuotas, datos.Frecuencia, datos.PrimerVencimiento))
            factura.Cuotas.Add(new Cuota { Numero = c.Numero, Monto = c.Monto, Vencimiento = c.Vencimiento });

        db.Facturas.Add(factura);
        auditor.Registrar(db, AccionAuditoria.FacturaCreada,
            $"Factura {factura.Numero} · {cliente.NombreCompleto} · total {Moneda.Gs(factura.MontoTotal)}" +
            (factura.EntregaInicial > 0 ? $", entrega {Moneda.Gs(factura.EntregaInicial)}" : "") +
            $" · {factura.CantidadCuotas} cuotas ({factura.Frecuencia.ToString().ToLowerInvariant()})", cliente.Id);
        await db.GuardarAsync($"Ya existe una factura vigente con el N° {factura.Numero}.", ct);
        return factura.Id;
    }

    /// <summary>Anula una factura con motivo. Solo si no tiene pagos vigentes (primero se anulan los pagos).</summary>
    public async Task AnularAsync(Guid facturaId, string motivo, string usuario, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(motivo)) throw new ErrorDeNegocio("Escriba el motivo de la anulación.");
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var factura = await db.Facturas.Include(f => f.Cliente).FirstOrDefaultAsync(f => f.Id == facturaId, ct)
                      ?? throw new ErrorDeNegocio("La factura no existe.");
        if (factura.EstaAnulada) throw new ErrorDeNegocio("La factura ya está anulada.");
        if (await db.Pagos.AnyAsync(p => p.FacturaId == facturaId && p.AnuladoEn == null, ct))
            throw new ErrorDeNegocio("La factura tiene pagos vigentes. Primero anule esos pagos.");

        factura.AnuladaEn = DateTime.Now;
        factura.AnuladaPor = usuario;
        factura.MotivoAnulacion = motivo.Trim();
        auditor.Registrar(db, AccionAuditoria.FacturaAnulada,
            $"Factura {factura.Numero} · {factura.Cliente!.NombreCompleto} · total {Moneda.Gs(factura.MontoTotal)} · Motivo: {factura.MotivoAnulacion}",
            factura.ClienteId);
        await db.GuardarAsync("", ct);
    }
}
