using Cobranza.Core.Modelos;
using Cobranza.Core.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

public sealed class UsuariosServicio(IDbContextFactory<CobranzaDbContext> fabrica, Auditor auditor)
{
    private static readonly Dictionary<string, string> Etiquetas = new()
    {
        [nameof(Usuario.NombreCompleto)] = "Nombre", [nameof(Usuario.Rol)] = "Rol", [nameof(Usuario.Activo)] = "Activo",
    };

    public async Task<List<Usuario>> ListarAsync(CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        return await db.Usuarios.AsNoTracking().OrderByDescending(u => u.Activo).ThenBy(u => u.NombreCompleto).ToListAsync(ct);
    }

    public async Task CrearAsync(string nombreCompleto, string nombreUsuario, string clave, Rol rol, CancellationToken ct = default)
    {
        try { AutenticacionServicio.ValidarNuevo(nombreCompleto, nombreUsuario, clave); }
        catch (ArgumentException ex) { throw new ErrorDeNegocio(ex.Message); }

        await using var db = await fabrica.CreateDbContextAsync(ct);
        var usuario = new Usuario
        {
            NombreCompleto = nombreCompleto.Trim(),
            NombreUsuario = nombreUsuario.Trim(),
            ClaveHash = ClaveHasher.Hashear(clave),
            Rol = rol,
            Activo = true,
            CreadoEn = DateTime.Now,
        };
        db.Usuarios.Add(usuario);
        auditor.Registrar(db, AccionAuditoria.UsuarioCreado, $"{usuario.NombreUsuario} ({usuario.NombreCompleto}) · rol {Permisos.Nombre(rol)}");
        await db.GuardarAsync($"Ya existe el usuario \"{nombreUsuario.Trim()}\".", ct);
    }

    public async Task ActualizarAsync(Guid id, string nombreCompleto, Rol rol, bool activo, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(nombreCompleto)) throw new ErrorDeNegocio("Escriba el nombre completo.");
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, ct) ?? throw new ErrorDeNegocio("El usuario no existe.");

        // Nunca dejar el sistema sin un administrador activo.
        var dejaDeSerAdmin = usuario is { Rol: Rol.Administrador, Activo: true } && (rol != Rol.Administrador || !activo);
        if (dejaDeSerAdmin && !await db.Usuarios.AnyAsync(u => u.Id != id && u.Rol == Rol.Administrador && u.Activo, ct))
            throw new ErrorDeNegocio("Tiene que quedar al menos un administrador activo.");

        usuario.NombreCompleto = nombreCompleto.Trim();
        usuario.Rol = rol;
        usuario.Activo = activo;
        if (Cambios.Describir(db.Entry(usuario), Etiquetas) is { } cambios)
            auditor.Registrar(db, AccionAuditoria.UsuarioModificado, $"{usuario.NombreUsuario} · {cambios}");
        await db.GuardarAsync("", ct);
    }

    public async Task CambiarClaveAsync(Guid id, string clave, CancellationToken ct = default)
    {
        if (clave.Length < AutenticacionServicio.LargoMinimoClave)
            throw new ErrorDeNegocio($"La clave debe tener al menos {AutenticacionServicio.LargoMinimoClave} caracteres.");
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, ct) ?? throw new ErrorDeNegocio("El usuario no existe.");
        usuario.ClaveHash = ClaveHasher.Hashear(clave);
        auditor.Registrar(db, AccionAuditoria.ClaveCambiada, $"Clave de {usuario.NombreUsuario} ({usuario.NombreCompleto})");
        await db.GuardarAsync("", ct);
    }
}
