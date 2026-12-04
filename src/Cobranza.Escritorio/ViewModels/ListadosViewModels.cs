using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cobranza.Core.Formato;
using Cobranza.Core.Modelos;
using Cobranza.Core.Reglas;
using Cobranza.Core.Seguridad;
using Cobranza.Datos.Servicios;
using Cobranza.Escritorio.Infraestructura;

namespace Cobranza.Escritorio.ViewModels;

/// <summary>Base de los listados con búsqueda: colección filtrable y pie con totales.</summary>
public abstract partial class ListadoBase<TFila> : VistaBase where TFila : class
{
    protected readonly ObservableCollection<TFila> Filas = [];

    protected ListadoBase(Dialogos dialogos) : base(dialogos)
    {
        Lista = CollectionViewSource.GetDefaultView(Filas);
        Lista.Filter = o => Filtrar((TFila)o);
    }

    public ICollectionView Lista { get; }

    [ObservableProperty] public partial string Busqueda { get; set; } = "";
    [ObservableProperty] public partial TFila? Seleccionado { get; set; }
    [ObservableProperty] public partial string Pie { get; set; } = "";

    partial void OnBusquedaChanged(string value) => Refrescar();

    protected abstract bool Filtrar(TFila fila);
    protected abstract string ArmarPie(IReadOnlyList<TFila> visibles);

    protected void Reemplazar(IEnumerable<TFila> filas)
    {
        Filas.Clear();
        foreach (var f in filas) Filas.Add(f);
        Refrescar();
    }

    protected void Refrescar()
    {
        Lista.Refresh();
        Pie = ArmarPie(Lista.Cast<TFila>().ToList());
    }
}

// ───────────────────────────── Facturas ─────────────────────────────

public partial class FacturasViewModel(FacturasServicio facturas, Navegador navegador, Sesion sesion, Dialogos dialogos)
    : ListadoBase<FacturaFila>(dialogos)
{
    public bool PuedeFacturar { get; } = sesion.Puede(Permiso.CargarFactura);
    public bool PuedeAnular { get; } = sesion.Puede(Permiso.Anular);

    public static IReadOnlyList<Opcion<string>> Estados { get; } =
        [new("", "Todas"), new("Vigente", "Con saldo"), new("Pagada", "Pagadas"), new("Anulada", "Anuladas")];

    [ObservableProperty] public partial string Estado { get; set; } = "";
    partial void OnEstadoChanged(string value) => Refrescar();

    public override Task CargarAsync() => RecargarAsync(async () =>
        Reemplazar((await facturas.ListarAsync()).Select(f => new FacturaFila(f))));

    protected override bool Filtrar(FacturaFila f) =>
        (Estado == "" || f.Estado == Estado) && Core.Reglas.Busqueda.Coincide(Busqueda, f.Numero, f.Cliente, f.Cedula);

    protected override string ArmarPie(IReadOnlyList<FacturaFila> v) =>
        $"{v.Count} facturas · Total facturado {Moneda.Gs(v.Where(f => !f.Anulado).Sum(f => f.Datos.Total))} · Saldo {Moneda.Gs(v.Where(f => !f.Anulado).Sum(f => f.Datos.Saldo))}";

    [RelayCommand]
    private async Task NuevaAsync()
    {
        if (Dialogos.ElegirCliente("¿A qué cliente se le hace la factura?") is { } id && Dialogos.NuevaFactura(id))
            await CargarAsync();
    }

    [RelayCommand]
    private Task VerFichaAsync() => Seleccionado is { } f ? navegador.AbrirFichaAsync(f.Datos.ClienteId) : Task.CompletedTask;

    [RelayCommand]
    private async Task AnularAsync()
    {
        if (Seleccionado is not { Anulado: false } f) { Dialogos.Aviso("Elija una factura vigente."); return; }
        var motivo = Dialogos.PedirMotivo("Anular factura", $"Factura {f.Numero} de {f.Cliente}. Solo se puede anular si no tiene pagos vigentes.");
        if (motivo is null) return;
        await IntentarAsync(async () =>
        {
            await facturas.AnularAsync(f.Datos.Id, motivo, sesion.UsuarioActual.NombreCompleto);
            await CargarAsync();
        });
    }
}

public sealed class FacturaFila(FacturaResumen f)
{
    public FacturaResumen Datos => f;
    public string Numero => f.Numero;
    public DateOnly Fecha => f.Fecha;
    public string Cliente => f.Cliente;
    public string Cedula => f.Cedula;
    public string Total => Moneda.Numero(f.Total);
    public string Frecuencia => f.Frecuencia.ToString();
    public string Cuotas => $"{f.CuotasPagadas} de {f.CantidadCuotas}";
    public string Saldo => f.AnuladaEn is null ? Moneda.Numero(f.Saldo) : "";
    public bool Anulado => f.AnuladaEn is not null;
    public string Estado => Anulado ? "Anulada" : f.Saldo == 0 ? "Pagada" : "Vigente";
    public string EstadoTexto => Anulado ? $"Anulada: {f.MotivoAnulacion}" : Estado;
}

// ───────────────────────────── Pagos ─────────────────────────────

public partial class PagosViewModel(PagosServicio pagos, Navegador navegador, Sesion sesion, Dialogos dialogos)
    : ListadoBase<PagoFila>(dialogos)
{
    public bool PuedeCobrar { get; } = sesion.Puede(Permiso.RegistrarPago);
    public bool PuedeAnular { get; } = sesion.Puede(Permiso.Anular);

    [ObservableProperty] public partial DateTime? Desde { get; set; } = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
    [ObservableProperty] public partial DateTime? Hasta { get; set; } = DateTime.Today;
    [ObservableProperty] public partial bool MostrarAnulados { get; set; } = true;

    partial void OnDesdeChanged(DateTime? value) => _ = CargarAsync();
    partial void OnHastaChanged(DateTime? value) => _ = CargarAsync();
    partial void OnMostrarAnuladosChanged(bool value) => Refrescar();

    public override Task CargarAsync() => RecargarAsync(async () =>
    {
        if (Desde is null || Hasta is null) return;
        var lista = await pagos.ListarAsync(DateOnly.FromDateTime(Desde.Value), DateOnly.FromDateTime(Hasta.Value));
        Reemplazar(lista.Select(p => new PagoFila(p)));
    });

    protected override bool Filtrar(PagoFila p) =>
        (MostrarAnulados || !p.Anulado) && Core.Reglas.Busqueda.Coincide(Busqueda, p.Recibo, p.Cliente, p.Datos.Cedula, p.Factura, p.Usuario);

    protected override string ArmarPie(IReadOnlyList<PagoFila> v) =>
        $"{v.Count(p => !p.Anulado)} pagos vigentes · Cobrado {Moneda.Gs(v.Where(p => !p.Anulado).Sum(p => p.Datos.Monto))}"
        + (v.Any(p => p.Anulado) ? $" · {v.Count(p => p.Anulado)} anulados" : "");

    [RelayCommand]
    private async Task RegistrarAsync()
    {
        if (Dialogos.ElegirCliente("¿Qué cliente paga?") is { } id && Dialogos.RegistrarPago(id))
            await CargarAsync();
    }

    [RelayCommand]
    private Task VerFichaAsync() => Seleccionado is { } p ? navegador.AbrirFichaAsync(p.Datos.ClienteId) : Task.CompletedTask;

    [RelayCommand]
    private async Task AnularAsync()
    {
        if (Seleccionado is not { Anulado: false } p) { Dialogos.Aviso("Elija un pago vigente."); return; }
        var motivo = Dialogos.PedirMotivo("Anular pago", $"Recibo {p.Recibo} de {p.Cliente} por Gs. {p.Monto}. Lo cobrado vuelve a quedar pendiente.");
        if (motivo is null) return;
        await IntentarAsync(async () =>
        {
            await pagos.AnularAsync(p.Datos.Id, motivo, sesion.UsuarioActual.NombreCompleto);
            await CargarAsync();
        });
    }
}

public sealed class PagoFila(PagoResumen p)
{
    public PagoResumen Datos => p;
    public DateTime Fecha => p.Fecha;
    public string Recibo => p.Recibo;
    public string Cliente => p.Cliente;
    public string Factura => p.Factura;
    public string Cuotas => p.Cuotas;
    public string Monto => Moneda.Numero(p.Monto);
    public string Metodo => p.Metodo.ToString();
    public string Usuario => p.Usuario;
    public bool Anulado => p.AnuladoEn is not null;
    public string Estado => Anulado ? $"Anulado por {p.AnuladoPor}: {p.Motivo}" : "";
}

// ───────────────────────────── Promesas ─────────────────────────────

public partial class PromesasViewModel(PromesasServicio promesas, Navegador navegador, Sesion sesion, Dialogos dialogos)
    : ListadoBase<PromesaFila>(dialogos)
{
    public bool PuedePrometer { get; } = sesion.Puede(Permiso.RegistrarPromesa);

    public static IReadOnlyList<Opcion<EstadoPromesa?>> Estados { get; } =
    [
        new(null, "Todas"), new(EstadoPromesa.Pendiente, "Pendientes"),
        new(EstadoPromesa.Incumplida, "Incumplidas"), new(EstadoPromesa.Cumplida, "Cumplidas"),
    ];

    [ObservableProperty] public partial EstadoPromesa? Estado { get; set; } = EstadoPromesa.Pendiente;
    partial void OnEstadoChanged(EstadoPromesa? value) => Refrescar();

    public override Task CargarAsync() => RecargarAsync(async () =>
        Reemplazar((await promesas.ListarAsync(DateOnly.FromDateTime(DateTime.Today))).Select(p => new PromesaFila(p))));

    protected override bool Filtrar(PromesaFila p) =>
        (Estado is null || p.Datos.Estado == Estado) && Core.Reglas.Busqueda.Coincide(Busqueda, p.Cliente, p.Datos.Telefono, p.Factura);

    protected override string ArmarPie(IReadOnlyList<PromesaFila> v) =>
        $"{v.Count} promesas · {v.Count(p => p.Datos.Estado == EstadoPromesa.Pendiente)} pendientes · {v.Count(p => p.Datos.Estado == EstadoPromesa.Incumplida)} incumplidas";

    [RelayCommand]
    private async Task NuevaAsync()
    {
        if (Dialogos.ElegirCliente("¿Qué cliente prometió pagar?") is { } id && Dialogos.NuevaPromesa(id))
            await CargarAsync();
    }

    [RelayCommand]
    private Task VerFichaAsync() => Seleccionado is { } p ? navegador.AbrirFichaAsync(p.Datos.ClienteId) : Task.CompletedTask;
}

public sealed class PromesaFila(PromesaResumen p)
{
    public PromesaResumen Datos => p;
    public DateOnly Fecha => p.FechaPrometida;
    public string Cliente => p.Cliente;
    public string Telefono => p.Telefono;
    public string Factura => p.Factura;
    public string Cuota => p.Cuota;
    public string Monto => p.Monto is { } m ? Moneda.Numero(m) : "";
    public string Nota => p.Nota ?? "";
    public string CargadaPor => $"{p.CreadaPor} ({p.CreadaEn:dd/MM})";
    public bool Incumplida => p.Estado == EstadoPromesa.Incumplida;
    public bool Cumplida => p.Estado == EstadoPromesa.Cumplida;
    public string Estado => p.Estado switch
    {
        EstadoPromesa.Cumplida => "Cumplida",
        EstadoPromesa.Incumplida => "Incumplida",
        _ => "Pendiente",
    };
}
