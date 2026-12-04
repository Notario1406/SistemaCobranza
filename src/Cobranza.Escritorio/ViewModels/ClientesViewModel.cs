using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cobranza.Core.Formato;
using Cobranza.Core.Reglas;
using Cobranza.Core.Seguridad;
using Cobranza.Datos.Servicios;
using Cobranza.Escritorio.Infraestructura;

namespace Cobranza.Escritorio.ViewModels;

public partial class ClientesViewModel : VistaBase
{
    private readonly ClientesServicio _clientes;
    private readonly Navegador _navegador;
    private readonly ObservableCollection<ClienteFila> _filas = [];

    public ClientesViewModel(ClientesServicio clientes, Navegador navegador, Sesion sesion, Dialogos dialogos) : base(dialogos)
    {
        _clientes = clientes;
        _navegador = navegador;
        PuedeEditar = sesion.Puede(Permiso.EditarCliente);
        PuedeFacturar = sesion.Puede(Permiso.CargarFactura);
        PuedeCobrar = sesion.Puede(Permiso.RegistrarPago);
        Lista = CollectionViewSource.GetDefaultView(_filas);
        Lista.Filter = Filtrar;
    }

    public ICollectionView Lista { get; }
    public bool PuedeEditar { get; }
    public bool PuedeFacturar { get; }
    public bool PuedeCobrar { get; }

    public static IReadOnlyList<Opcion<SituacionCliente?>> Situaciones { get; } =
    [
        new(null, "Todas las situaciones"),
        new(SituacionCliente.AlDia, "Al día"),
        new(SituacionCliente.Atrasado, "Atrasados (hasta 30 días)"),
        new(SituacionCliente.Moroso, "Morosos (más de 30 días)"),
        new(SituacionCliente.SinDeuda, "Sin deuda"),
    ];

    [ObservableProperty] public partial string Busqueda { get; set; } = "";
    [ObservableProperty] public partial SituacionCliente? Situacion { get; set; }
    [ObservableProperty] public partial ClienteFila? Seleccionado { get; set; }
    [ObservableProperty] public partial string Pie { get; set; } = "";

    partial void OnBusquedaChanged(string value) => Refrescar();
    partial void OnSituacionChanged(SituacionCliente? value) => Refrescar();

    public override Task CargarAsync() => RecargarAsync(async () =>
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var id = Seleccionado?.Id;
        var lista = await _clientes.ListarAsync();
        _filas.Clear();
        foreach (var c in lista) _filas.Add(new ClienteFila(c, hoy));
        Refrescar();
        Seleccionado = _filas.FirstOrDefault(f => f.Id == id);
    });

    private bool Filtrar(object o)
    {
        var f = (ClienteFila)o;
        if (Situacion is { } s && f.Situacion != s) return false;
        var c = f.Datos;
        return Core.Reglas.Busqueda.Coincide(Busqueda, c.Nombre, c.Cedula, c.Telefono, c.Whatsapp, c.Direccion, c.Barrio, c.Ciudad);
    }

    private void Refrescar()
    {
        Lista.Refresh();
        var visibles = Lista.Cast<ClienteFila>().ToList();
        Pie = $"{visibles.Count} de {_filas.Count} clientes · Saldo {Moneda.Gs(visibles.Sum(f => f.Datos.Saldo))}";
    }

    [RelayCommand]
    private async Task NuevoAsync()
    {
        if (Dialogos.EditarCliente(null) is { } id)
        {
            await CargarAsync();
            Seleccionado = _filas.FirstOrDefault(f => f.Id == id);
        }
    }

    [RelayCommand]
    private async Task EditarAsync()
    {
        if (Seleccionado is { } s && Dialogos.EditarCliente(s.Id) is not null) await CargarAsync();
    }

    [RelayCommand]
    private Task VerFichaAsync() => Seleccionado is { } s ? _navegador.AbrirFichaAsync(s.Id) : Task.CompletedTask;

    [RelayCommand]
    private async Task NuevaFacturaAsync()
    {
        if (Seleccionado is { } s && Dialogos.NuevaFactura(s.Id)) await CargarAsync();
    }

    [RelayCommand]
    private async Task CobrarAsync()
    {
        if (Seleccionado is { } s && Dialogos.RegistrarPago(s.Id)) await CargarAsync();
    }
}

public sealed class ClienteFila(ClienteResumen c, DateOnly hoy)
{
    public ClienteResumen Datos => c;
    public Guid Id => c.Id;
    public string Nombre => c.Nombre;
    public string Cedula => c.Cedula;
    public string Telefono => c.Telefono;
    public string Barrio => c.Barrio;
    public string Ciudad => c.Ciudad;
    public int Facturas => c.FacturasVigentes;
    public string Saldo => c.Saldo > 0 ? Moneda.Numero(c.Saldo) : "";
    public long SaldoNumero => c.Saldo;
    public SituacionCliente Situacion { get; } = Core.Reglas.Situacion.DeCliente(c.Saldo, c.PrimerVencimientoImpago, hoy);
    public int DiasAtraso { get; } = Core.Reglas.Situacion.DiasAtraso(c.PrimerVencimientoImpago, hoy);

    public string SituacionTexto => Situacion switch
    {
        SituacionCliente.Atrasado or SituacionCliente.Moroso => $"{Core.Reglas.Situacion.Nombre(Situacion)} ({DiasAtraso} días)",
        _ => Core.Reglas.Situacion.Nombre(Situacion),
    };

    public string Estado => c.Estado switch
    {
        Core.Modelos.EstadoCliente.Suspendido => "Suspendido",
        Core.Modelos.EstadoCliente.Inactivo => "Inactivo",
        _ => "",
    };
}
