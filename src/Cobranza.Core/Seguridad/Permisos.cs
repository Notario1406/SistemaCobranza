using Cobranza.Core.Modelos;

namespace Cobranza.Core.Seguridad;

public enum Permiso
{
    EditarCliente,
    CargarFactura,
    RegistrarPago,
    RegistrarPromesa,
    RegistrarNota,
    ImportarExcel,
    ExportarReportes,
    CerrarCaja,
    GestionarUsuarios,
    VerAuditoria,
    Anular,
    Configurar,
}

public static class Permisos
{
    private static readonly IReadOnlyDictionary<Rol, HashSet<Permiso>> PorRol = new Dictionary<Rol, HashSet<Permiso>>
    {
        [Rol.Administrador] = [.. Enum.GetValues<Permiso>()],
        [Rol.Supervisor] = [.. Enum.GetValues<Permiso>().Except([Permiso.GestionarUsuarios, Permiso.Configurar])],
        [Rol.Cobrador] = [Permiso.RegistrarPago, Permiso.RegistrarPromesa, Permiso.RegistrarNota, Permiso.ExportarReportes],
        [Rol.Caja] = [Permiso.EditarCliente, Permiso.CargarFactura, Permiso.RegistrarPago, Permiso.CerrarCaja, Permiso.ExportarReportes],
        [Rol.SoloLectura] = [],
    };

    public static bool Tiene(Rol rol, Permiso permiso) => PorRol[rol].Contains(permiso);

    public static string Nombre(Rol rol) => rol switch
    {
        Rol.Administrador => "Administrador",
        Rol.Supervisor => "Supervisor",
        Rol.Cobrador => "Cobrador",
        Rol.Caja => "Caja",
        Rol.SoloLectura => "Solo lectura",
        _ => rol.ToString(),
    };
}
