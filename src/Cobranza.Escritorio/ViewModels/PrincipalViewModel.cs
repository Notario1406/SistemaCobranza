using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cobranza.Core.Seguridad;
using Cobranza.Datos.Servicios;
using Cobranza.Escritorio.Infraestructura;

namespace Cobranza.Escritorio.ViewModels;

/// <summary>Una opción del menú lateral: su nombre, la pantalla que abre y el permiso que hace falta.</summary>
public partial class SeccionMenu(string nombre, Type pantalla) : ObservableObject
{
    public string Nombre { get; } = nombre;
    public Type Pantalla { get; } = pantalla;
    [ObservableProperty] public partial bool Activa { get; set; }
}

public partial class PrincipalViewModel : ObservableObject
{
    private readonly Sesion _sesion;
    private readonly EmpresaServicio _empresa;
    private readonly Navegador _navegador;
    private readonly CopiasAutomaticas _copias;

    public PrincipalViewModel(Sesion sesion, EmpresaServicio empresa, Navegador navegador, CopiasAutomaticas copias)
    {
        _sesion = sesion;
        _empresa = empresa;
        _navegador = navegador;
        _copias = copias;

        // Cada usuario ve solo las secciones que su rol permite.
        var todas = new (string Nombre, Type Pantalla, Permiso? Permiso)[]
        {
            ("Cobros del día", typeof(CobrosViewModel), null),
            ("Clientes", typeof(ClientesViewModel), null),
            ("Facturas", typeof(FacturasViewModel), null),
            ("Pagos", typeof(PagosViewModel), null),
            ("Promesas", typeof(PromesasViewModel), null),
            ("Cierre de caja", typeof(CajaViewModel), Permiso.CerrarCaja),
            ("Reportes", typeof(ReportesViewModel), Permiso.ExportarReportes),
            ("Usuarios", typeof(UsuariosViewModel), Permiso.GestionarUsuarios),
            ("Auditoría", typeof(AuditoriaViewModel), Permiso.VerAuditoria),
            ("Configuración", typeof(ConfiguracionViewModel), Permiso.Configurar),
        };
        Secciones = todas.Where(s => s.Permiso is null || sesion.Puede(s.Permiso.Value))
            .Select(s => new SeccionMenu(s.Nombre, s.Pantalla)).ToList();
    }

    public event Action? CerrarSesionPedido;

    public IReadOnlyList<SeccionMenu> Secciones { get; }

    [ObservableProperty] public partial string NombreEmpresa { get; set; } = "";
    [ObservableProperty] public partial object? Actual { get; set; }
    [ObservableProperty] public partial string EstadoCopia { get; set; } = "";
    [ObservableProperty] public partial bool CopiaConError { get; set; }

    public string Usuario => _sesion.UsuarioActual.NombreCompleto;
    public string Rol => Permisos.Nombre(_sesion.UsuarioActual.Rol);
    public bool ModoDemo => _sesion.ModoDemo;

    public string Conexion =>
        $"{(_sesion.Conexion.EsPcPrincipal ? "PC principal" : "PC adicional")} · Servidor {_sesion.Conexion.Servidor} · Base {_sesion.Conexion.BaseDeDatos}";

    public async Task IniciarAsync()
    {
        _navegador.AlNavegar = pantalla =>
        {
            Actual = pantalla;
            if (pantalla is ConfiguracionViewModel config)
                config.EmpresaCambiada += async () => NombreEmpresa = (await _empresa.ObtenerAsync()).Nombre;
        };
        NombreEmpresa = (await _empresa.ObtenerAsync()).Nombre;
        _copias.AlCambiarEstado = (texto, error) => { EstadoCopia = texto; CopiaConError = error; };
        _copias.Iniciar();
        await IrAAsync(Secciones[0]);
    }

    [RelayCommand]
    private Task IrAAsync(SeccionMenu seccion)
    {
        foreach (var s in Secciones) s.Activa = s == seccion;
        return _navegador.IrAAsync(seccion.Pantalla);
    }

    [RelayCommand]
    private void CerrarSesion()
    {
        _navegador.Reiniciar();
        _copias.Detener();
        _copias.AlCambiarEstado = null;
        _sesion.Usuario = null;
        CerrarSesionPedido?.Invoke();
    }
}
