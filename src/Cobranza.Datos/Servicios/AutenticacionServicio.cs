using Cobranza.Core.Modelos;
using Cobranza.Core.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

public sealed class AutenticacionServicio(IDbContextFactory<CobranzaDbContext> fabrica, Auditor auditor)
{
    public const int LargoMinimoClave = 6;

    // Hash de relleno: si el usuario no existe se verifica igual, para tardar lo mismo
    // y no revelar qué nombres de usuario existen.
    private static readonly string HashDeRelleno = ClaveHasher.Hashear(Guid.NewGuid().ToString());

    public async Task<bool> HayUsuariosAsync(CancellationToken ct = default)
    {
        await using var db = await fabrica.CreateDbContextAsync(ct);
        return await db.Usuarios.AnyAsync(ct);
    }

    /// <summary>Devuelve el usuario si el nombre y la clave son correctos y está activo; si no, null.</summary>
    public async Task<Usuario?> IniciarSesionAsync(string nombreUsuario, string clave, CancellationToken ct = default)
    {
        var nombre = nombreUsuario.Trim();
        await using var db = await fabrica.CreateDbContextAsync(ct);
        var usuario = await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.NombreUsuario == nombre, ct);

        var claveOk = ClaveHasher.Verificar(clave, usuario?.ClaveHash ?? HashDeRelleno);
        if (usuario is { Activo: true } && claveOk)
        {
            await auditor.RegistrarAsync(AccionAuditoria.InicioSesion, $"Ingresó {usuario.NombreUsuario}", usuario.Id, usuario.NombreCompleto, ct);
            return usuario;
        }

        var motivo = usuario is null ? "el usuario no existe" : !claveOk ? "clave incorrecta" : "el usuario está desactivado";
        await auditor.RegistrarAsync(AccionAuditoria.IngresoFallido, $"Intentó entrar como «{nombre}»: {motivo}", usuario?.Id, nombre, ct);
        return null;
    }

    /// <summary>Primer uso del sistema: crea el administrador. Solo funciona si todavía no hay ningún usuario.</summary>
    public async Task<Usuario> CrearPrimerAdministradorAsync(
        string nombreCompleto, string nombreUsuario, string clave, CancellationToken ct = default)
    {
        ValidarNuevo(nombreCompleto, nombreUsuario, clave);

        await using var db = await fabrica.CreateDbContextAsync(ct);
        if (await db.Usuarios.AnyAsync(ct))
            throw new InvalidOperationException("Ya existe un usuario. Inicie sesión con él.");

        var usuario = new Usuario
        {
            NombreCompleto = nombreCompleto.Trim(),
            NombreUsuario = nombreUsuario.Trim(),
            ClaveHash = ClaveHasher.Hashear(clave),
            Rol = Rol.Administrador,
            Activo = true,
            CreadoEn = DateTime.Now,
        };
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync(ct);
        await auditor.RegistrarAsync(AccionAuditoria.UsuarioCreado,
            $"Primer administrador: {usuario.NombreUsuario} ({usuario.NombreCompleto})", usuario.Id, usuario.NombreCompleto, ct);
        return usuario;
    }

    public static void ValidarNuevo(string nombreCompleto, string nombreUsuario, string clave)
    {
        if (string.IsNullOrWhiteSpace(nombreCompleto))
            throw new ArgumentException("Escriba el nombre completo.");
        if (string.IsNullOrWhiteSpace(nombreUsuario) || nombreUsuario.Trim().Contains(' '))
            throw new ArgumentException("El usuario no puede estar vacío ni tener espacios.");
        if (clave.Length < LargoMinimoClave)
            throw new ArgumentException($"La clave debe tener al menos {LargoMinimoClave} caracteres.");
    }
}
