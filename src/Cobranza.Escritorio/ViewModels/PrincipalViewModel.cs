using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cobranza.Core.Seguridad;
using Cobranza.Datos.Servicios;

namespace Cobranza.Escritorio.ViewModels;

public sealed record SeccionMenu(string Nombre, bool Disponible)
{
    public string Ayuda => Disponible ? Nombre : $"{Nombre} (próximamente)";
}

public partial class PrincipalViewModel(Sesion sesion, EmpresaServicio empresa, CobrosViewModel cobros) : ObservableObject
{
    public event Action? CerrarSesionPedido;

    public CobrosViewModel Cobros { get; } = cobros;

    [ObservableProperty] public partial string NombreEmpresa { get; set; } = "";

    public string Usuario => sesion.UsuarioActual.NombreCompleto;
    public string Rol => Permisos.Nombre(sesion.UsuarioActual.Rol);
    public bool ModoDemo => sesion.ModoDemo;

    public string Conexion =>
        $"{(sesion.Conexion.EsPcPrincipal ? "PC principal" : "PC adicional")} · Servidor {sesion.Conexion.Servidor} · Base {sesion.Conexion.BaseDeDatos}";

    // El resto de las secciones se habilitan en las próximas etapas.
    public IReadOnlyList<SeccionMenu> Secciones { get; } =
    [
        new("Cobros del día", true),
        new("Clientes", false),
        new("Facturas", false),
        new("Pagos", false),
        new("Promesas", false),
        new("Cierre de caja", false),
        new("Reportes", false),
        new("Usuarios", false),
        new("Configuración", false),
    ];

    public async Task IniciarAsync()
    {
        NombreEmpresa = (await empresa.ObtenerAsync()).Nombre;
        await Cobros.CargarAsync();
    }

    [RelayCommand]
    private void CerrarSesion()
    {
        sesion.Usuario = null;
        CerrarSesionPedido?.Invoke();
    }
}
