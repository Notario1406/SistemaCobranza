using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cobranza.Core.Formato;
using Cobranza.Core.Reglas;
using Cobranza.Core.Seguridad;
using Cobranza.Datos.Servicios;
using Cobranza.Escritorio.Infraestructura;

namespace Cobranza.Escritorio.ViewModels;

/// <summary>Pantalla "Cobros del día": a quién hay que cobrar hoy, mañana, en los próximos días y los atrasados.</summary>
public partial class CobrosViewModel : VistaBase
{
    private readonly CobrosServicio _cobros;
    private readonly Navegador _navegador;
    private readonly ObservableCollection<ClienteCobroFila> _clientes = [];

    public CobrosViewModel(CobrosServicio cobros, Navegador navegador, Sesion sesion, Dialogos dialogos) : base(dialogos)
    {
        _cobros = cobros;
        _navegador = navegador;
        PuedeCobrar = sesion.Puede(Permiso.RegistrarPago);
        PuedePrometer = sesion.Puede(Permiso.RegistrarPromesa);
        Clientes = CollectionViewSource.GetDefaultView(_clientes);
        Clientes.Filter = Filtrar;
    }

    public ICollectionView Clientes { get; }
    public bool PuedeCobrar { get; }
    public bool PuedePrometer { get; }

    public IReadOnlyList<ResumenGrupo> Resumen { get; private set; } = [];

    public static int[] Rangos { get; } = [3, 7, 15, 30];

    public string FechaHoy
    {
        get
        {
            var texto = DateTime.Today.ToString("dddd, d 'de' MMMM 'de' yyyy", CultureInfo.CurrentCulture);
            return char.ToUpper(texto[0], CultureInfo.CurrentCulture) + texto[1..];
        }
    }

    [ObservableProperty] public partial int DiasAdelante { get; set; } = 7;

    /// <summary>null = todos los grupos.</summary>
    [ObservableProperty] public partial GrupoCobro? GrupoFiltro { get; set; }

    [ObservableProperty] public partial string Busqueda { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Lineas), nameof(TituloDetalle))]
    public partial ClienteCobroFila? Seleccionado { get; set; }

    [ObservableProperty] public partial LineaCobroFila? LineaSeleccionada { get; set; }
    [ObservableProperty] public partial string PieDeTabla { get; set; } = "";
    [ObservableProperty] public partial bool SinResultados { get; set; }

    public IReadOnlyList<LineaCobroFila> Lineas => Seleccionado?.Lineas ?? [];

    public string TituloDetalle => Seleccionado is null
        ? "Seleccione un cliente para ver sus cuotas"
        : $"Cuotas a cobrar — {Seleccionado.Cliente}";

    partial void OnDiasAdelanteChanged(int value) => _ = CargarAsync();
    partial void OnGrupoFiltroChanged(GrupoCobro? value) => Refiltrar();
    partial void OnBusquedaChanged(string value) => Refiltrar();

    public override Task CargarAsync() => RecargarAsync(async () =>
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var resultado = await _cobros.ObtenerAsync(hoy, DiasAdelante);

        var idSeleccionado = Seleccionado?.ClienteId;
        _clientes.Clear();
        foreach (var c in resultado) _clientes.Add(new ClienteCobroFila(c));

        Resumen = Enum.GetValues<GrupoCobro>()
            .Select(g => new ResumenGrupo(
                g,
                resultado.Count(c => c.Grupo == g),
                resultado.Where(c => c.Grupo == g).Sum(c => c.Total)))
            .ToList();
        OnPropertyChanged(nameof(Resumen));

        Refiltrar();
        Seleccionado = _clientes.FirstOrDefault(c => c.ClienteId == idSeleccionado);
    });

    [RelayCommand] private Task ActualizarAsync() => CargarAsync();

    [RelayCommand]
    private void FiltrarGrupo(GrupoCobro? grupo) => GrupoFiltro = GrupoFiltro == grupo ? null : grupo;

    [RelayCommand]
    private async Task CobrarAsync()
    {
        if (Seleccionado is null) { Dialogos.Aviso("Elija un cliente de la lista."); return; }
        if (Dialogos.RegistrarPago(Seleccionado.ClienteId, LineaSeleccionada?.FacturaId ?? Seleccionado.Lineas[0].FacturaId))
            await CargarAsync();
    }

    [RelayCommand]
    private async Task PromesaAsync()
    {
        if (Seleccionado is null) { Dialogos.Aviso("Elija un cliente de la lista."); return; }
        if (Dialogos.NuevaPromesa(Seleccionado.ClienteId, LineaSeleccionada?.CuotaId ?? Seleccionado.Lineas[0].CuotaId))
            await CargarAsync();
    }

    [RelayCommand]
    private Task VerFichaAsync() => Seleccionado is { } s ? _navegador.AbrirFichaAsync(s.ClienteId) : Task.CompletedTask;

    private bool Filtrar(object o)
    {
        var fila = (ClienteCobroFila)o;
        if (GrupoFiltro is { } g && fila.Grupo != g) return false;
        return Core.Reglas.Busqueda.Coincide(Busqueda, fila.Cliente, fila.Cedula, fila.Telefono, fila.Barrio, fila.Ciudad);
    }

    private void Refiltrar()
    {
        Clientes.Refresh();
        var visibles = Clientes.Cast<ClienteCobroFila>().ToList();
        SinResultados = visibles.Count == 0;
        PieDeTabla = $"{visibles.Count} clientes · Total a cobrar {Moneda.Gs(visibles.Sum(c => c.Total))}";
    }
}

public sealed record ResumenGrupo(GrupoCobro Grupo, int Clientes, long Total)
{
    public string Nombre => Grupo switch
    {
        GrupoCobro.Atrasado => "Atrasados",
        GrupoCobro.Hoy => "Cobrar hoy",
        GrupoCobro.Manana => "Mañana",
        _ => "Próximos días",
    };

    public string TextoClientes => Clientes == 1 ? "1 cliente" : $"{Clientes} clientes";
    public string TextoTotal => Moneda.Gs(Total);
}

/// <summary>Una fila de la tabla de clientes, con los textos ya formateados para mostrar.</summary>
public sealed class ClienteCobroFila(ClienteACobrar c)
{
    public Guid ClienteId => c.ClienteId;
    public string Cliente => c.Cliente;
    public string Cedula => c.Cedula;
    public string Telefono => c.Telefono;
    public string Barrio => c.Barrio;
    public string Ciudad => c.Ciudad;
    public GrupoCobro Grupo => c.Grupo;
    public long Total => c.Total;
    public string TotalTexto => Moneda.Numero(c.Total);
    public int CantidadCuotas => c.Lineas.Count;

    public string Situacion
    {
        get
        {
            var texto = CobrosDelDia.TextoDias(c.Lineas[0]);
            if (c.TienePromesaIncumplida) texto += " · promesa incumplida";
            return texto;
        }
    }

    public IReadOnlyList<LineaCobroFila> Lineas { get; } = c.Lineas.Select(l => new LineaCobroFila(l)).ToList();
}

public sealed class LineaCobroFila(LineaCobro l)
{
    public Guid CuotaId => l.Cuota.CuotaId;
    public Guid FacturaId => l.Cuota.FacturaId;
    public string Factura => l.Cuota.NumeroFactura;
    public string Cuota => $"{l.Cuota.NumeroCuota} de {l.Cuota.CantidadCuotas}";
    public DateOnly Vencimiento => l.Cuota.Vencimiento;
    public string Estado => CobrosDelDia.TextoDias(l);
    public GrupoCobro Grupo => CobrosDelDia.GrupoPorDias(l.Dias);
    public string SaldoTexto => Moneda.Numero(l.Cuota.Saldo);

    public string Promesa =>
        l.PorPromesa ? $"Prometió para el {l.Cuota.FechaPromesa:dd/MM}" + (l.Cuota.MontoPromesa is { } m ? $" ({Moneda.Gs(m)})" : "")
        : l.PromesaIncumplida ? $"Incumplida ({l.Cuota.FechaPromesa:dd/MM})"
        : "";

    public bool PromesaIncumplida => l.PromesaIncumplida;
    public bool PorPromesa => l.PorPromesa;
}
