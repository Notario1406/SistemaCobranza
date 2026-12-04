using Cobranza.Core.Modelos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Cobranza.Datos.Servicios;

/// <summary>Quién está usando el programa. Lo implementa la sesión de la aplicación de escritorio.</summary>
public interface IUsuarioActual
{
    Guid? Id { get; }
    string Nombre { get; }
}

/// <summary>
/// Anota en la tabla Auditoria las acciones importantes. El registro se agrega al mismo
/// guardado que la acción: si la acción se guarda, el registro también (y si falla, ninguno).
/// </summary>
public sealed class Auditor(IDbContextFactory<CobranzaDbContext> fabrica, IUsuarioActual actual)
{
    public void Registrar(CobranzaDbContext db, AccionAuditoria accion, string detalle, Guid? clienteId = null) =>
        db.Auditoria.Add(Crear(accion, detalle, clienteId, actual.Id, actual.Nombre));

    /// <summary>
    /// Registro suelto, para lo que no guarda otros datos (inicio de sesión, copias).
    /// Si no se puede anotar, no se interrumpe lo que estaba haciendo el usuario.
    /// </summary>
    public async Task RegistrarAsync(AccionAuditoria accion, string detalle, Guid? usuarioId = null, string? usuario = null,
        CancellationToken ct = default)
    {
        try
        {
            await using var db = await fabrica.CreateDbContextAsync(ct);
            db.Auditoria.Add(Crear(accion, detalle, null, usuarioId ?? actual.Id, usuario ?? actual.Nombre));
            await db.SaveChangesAsync(ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            // La auditoría no debe impedir trabajar (por ejemplo, si se cortó la red un instante).
        }
    }

    private static RegistroAuditoria Crear(AccionAuditoria accion, string detalle, Guid? clienteId, Guid? usuarioId, string usuario) => new()
    {
        Fecha = DateTime.Now,
        UsuarioId = usuarioId,
        Usuario = Recortar(usuario, 200),
        Equipo = Recortar(Environment.MachineName, 100),
        Accion = accion,
        Detalle = Recortar(detalle, 2000),
        ClienteId = clienteId,
    };

    private static string Recortar(string texto, int largo) => texto.Length <= largo ? texto : texto[..(largo - 1)] + "…";
}

/// <summary>Describe qué cambió en una entidad: «Teléfono: 0981 111 → 0982 222».</summary>
internal static class Cambios
{
    /// <summary>Null si no cambió ninguna de las propiedades indicadas.</summary>
    public static string? Describir(EntityEntry entrada, IReadOnlyDictionary<string, string> etiquetas)
    {
        var partes = new List<string>();
        foreach (var (propiedad, etiqueta) in etiquetas)
        {
            var p = entrada.Property(propiedad);
            if (!Equals(p.OriginalValue, p.CurrentValue))
                partes.Add($"{etiqueta}: «{Texto(p.OriginalValue)}» → «{Texto(p.CurrentValue)}»");
        }
        return partes.Count == 0 ? null : string.Join(" · ", partes);
    }

    private static string Texto(object? valor) => valor switch
    {
        null => "",
        bool b => b ? "sí" : "no",
        _ => valor.ToString() ?? "",
    };
}
