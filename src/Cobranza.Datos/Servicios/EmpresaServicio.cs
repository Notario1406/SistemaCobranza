using Cobranza.Core.Modelos;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

public sealed class EmpresaServicio(IDbContextFactory<CobranzaDbContext> fabrica, Auditor auditor)
{
    private static readonly Dictionary<string, string> Etiquetas = new()
    {
        [nameof(Empresa.Nombre)] = "Nombre", [nameof(Empresa.Ruc)] = "RUC",
        [nameof(Empresa.Direccion)] = "Dirección", [nameof(Empresa.Telefono)] = "Teléfono",
    };

    public async Task<Empresa> ObtenerAsync(CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        return await db.Empresa.AsNoTracking().FirstOrDefaultAsync(ct) ?? new Empresa();
    }

    /// <summary>Guarda los datos del comercio (no toca la configuración de copias).</summary>
    public async Task GuardarAsync(Empresa datos, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(datos.Nombre)) throw new ErrorDeNegocio("Escriba el nombre del comercio.");
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var empresa = await db.Empresa.FirstOrDefaultAsync(ct);
        if (empresa is null)
        {
            empresa = new Empresa { Id = 1 };
            db.Empresa.Add(empresa);
        }
        var logoCambio = !(empresa.Logo ?? []).AsSpan().SequenceEqual(datos.Logo ?? []);

        empresa.Nombre = datos.Nombre.Trim();
        empresa.Ruc = string.IsNullOrWhiteSpace(datos.Ruc) ? null : datos.Ruc.Trim();
        empresa.Direccion = string.IsNullOrWhiteSpace(datos.Direccion) ? null : datos.Direccion.Trim();
        empresa.Telefono = string.IsNullOrWhiteSpace(datos.Telefono) ? null : datos.Telefono.Trim();
        empresa.Logo = datos.Logo;

        var cambios = new[] { Cambios.Describir(db.Entry(empresa), Etiquetas), logoCambio ? "Logo cambiado" : null }
            .Where(c => c is not null).ToList();
        if (cambios.Count > 0)
            auditor.Registrar(db, AccionAuditoria.ConfiguracionModificada, "Datos del comercio · " + string.Join(" · ", cambios));
        await db.GuardarAsync("", ct);
    }
}
