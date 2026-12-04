using Cobranza.Core.Modelos;
using Cobranza.Core.Reglas;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

public sealed record ClienteResumen(
    Guid Id, string Nombre, string Cedula, string Telefono, string? Whatsapp, string Direccion, string Barrio,
    string Ciudad, EstadoCliente Estado, int FacturasVigentes, long Saldo, DateOnly? PrimerVencimientoImpago);

public sealed class ClientesServicio(IDbContextFactory<CobranzaDbContext> fabrica, Auditor auditor)
{
    private static readonly Dictionary<string, string> Etiquetas = new()
    {
        [nameof(Cliente.Nombre)] = "Nombre", [nameof(Cliente.Apellido)] = "Apellido", [nameof(Cliente.Cedula)] = "C.I.",
        [nameof(Cliente.Telefono)] = "Teléfono", [nameof(Cliente.Whatsapp)] = "WhatsApp", [nameof(Cliente.Direccion)] = "Dirección",
        [nameof(Cliente.Barrio)] = "Barrio", [nameof(Cliente.Ciudad)] = "Ciudad", [nameof(Cliente.Referencia)] = "Referencia",
        [nameof(Cliente.LugarTrabajo)] = "Lugar de trabajo", [nameof(Cliente.TelefonoLaboral)] = "Teléfono laboral",
        [nameof(Cliente.UbicacionUrl)] = "Ubicación", [nameof(Cliente.Estado)] = "Estado",
    };

    public async Task<List<ClienteResumen>> ListarAsync(CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        return await db.Clientes.AsNoTracking()
            .OrderBy(c => c.Apellido).ThenBy(c => c.Nombre)
            .Select(c => new ClienteResumen(
                c.Id, c.Apellido + ", " + c.Nombre, c.Cedula, c.Telefono, c.Whatsapp, c.Direccion, c.Barrio, c.Ciudad, c.Estado,
                c.Facturas.Count(f => f.AnuladaEn == null && f.Cuotas.Any(q => q.MontoPagado < q.Monto)),
                c.Facturas.Where(f => f.AnuladaEn == null).SelectMany(f => f.Cuotas).Sum(q => (long?)(q.Monto - q.MontoPagado)) ?? 0,
                c.Facturas.Where(f => f.AnuladaEn == null).SelectMany(f => f.Cuotas)
                    .Where(q => q.MontoPagado < q.Monto).Min(q => (DateOnly?)q.Vencimiento)))
            .ToListAsync(ct);
    }

    public async Task<Cliente?> ObtenerAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        return await db.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    /// <summary>Todo lo de un cliente para su ficha: facturas con cuotas y promesas, y pagos.</summary>
    public async Task<(Cliente Cliente, List<Pago> Pagos)> FichaAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var cliente = await db.Clientes.AsNoTracking()
            .Include(c => c.Facturas).ThenInclude(f => f.Cuotas).ThenInclude(q => q.Promesas)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new ErrorDeNegocio("El cliente no existe.");

        var pagos = await db.Pagos.AsNoTracking()
            .Include(p => p.Factura)
            .Include(p => p.Aplicaciones).ThenInclude(a => a.Cuota)
            .Where(p => p.ClienteId == id)
            .OrderByDescending(p => p.Fecha)
            .ToListAsync(ct);

        return (cliente, pagos);
    }

    /// <summary>Crea (Id vacío) o actualiza un cliente. Devuelve su Id.</summary>
    public async Task<Guid> GuardarAsync(Cliente datos, CancellationToken ct = default)
    {
        Validar(datos);
        await using var db = await fabrica.CreateDbContextAsync(ct);

        Cliente cliente;
        if (datos.Id == Guid.Empty)
        {
            cliente = new Cliente { FechaAlta = DateTime.Now };
            db.Clientes.Add(cliente);
        }
        else
        {
            cliente = await db.Clientes.FirstOrDefaultAsync(c => c.Id == datos.Id, ct)
                      ?? throw new ErrorDeNegocio("El cliente ya no existe.");
        }

        cliente.Nombre = datos.Nombre.Trim();
        cliente.Apellido = datos.Apellido.Trim();
        cliente.Cedula = datos.Cedula.Trim();
        cliente.Telefono = datos.Telefono.Trim();
        cliente.Whatsapp = Limpio(datos.Whatsapp);
        cliente.Direccion = datos.Direccion.Trim();
        cliente.Barrio = datos.Barrio.Trim();
        cliente.Ciudad = datos.Ciudad.Trim();
        cliente.Referencia = Limpio(datos.Referencia);
        cliente.LugarTrabajo = Limpio(datos.LugarTrabajo);
        cliente.TelefonoLaboral = Limpio(datos.TelefonoLaboral);
        cliente.UbicacionUrl = Limpio(datos.UbicacionUrl);
        cliente.Estado = datos.Estado;

        if (datos.Id == Guid.Empty)
            auditor.Registrar(db, AccionAuditoria.ClienteCreado, $"{cliente.NombreCompleto} · C.I. {cliente.Cedula}", cliente.Id);
        else if (Cambios.Describir(db.Entry(cliente), Etiquetas) is { } cambios)
            auditor.Registrar(db, AccionAuditoria.ClienteModificado, $"{cliente.NombreCompleto} · {cambios}", cliente.Id);

        await db.GuardarAsync($"Ya hay un cliente con la C.I. {cliente.Cedula}.", ct);
        return cliente.Id;
    }

    private static void Validar(Cliente c)
    {
        if (string.IsNullOrWhiteSpace(c.Nombre)) throw new ErrorDeNegocio("Escriba el nombre.");
        if (string.IsNullOrWhiteSpace(c.Apellido)) throw new ErrorDeNegocio("Escriba el apellido.");
        if (string.IsNullOrWhiteSpace(c.Cedula)) throw new ErrorDeNegocio("Escriba la cédula.");
        if (string.IsNullOrWhiteSpace(c.Telefono)) throw new ErrorDeNegocio("Escriba al menos un teléfono.");
    }

    private static string? Limpio(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
