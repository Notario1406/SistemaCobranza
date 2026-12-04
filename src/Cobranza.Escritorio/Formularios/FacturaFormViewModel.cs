using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Cobranza.Core.Formato;
using Cobranza.Core.Modelos;
using Cobranza.Core.Reglas;
using Cobranza.Datos.Servicios;
using Cobranza.Escritorio.Infraestructura;

namespace Cobranza.Escritorio.Formularios;

/// <summary>Carga de una factura a crédito: arma y muestra el plan de cuotas mientras se escribe.</summary>
public partial class FacturaFormViewModel(FacturasServicio facturas, ClientesServicio clientes, Sesion sesion) : FormularioBase
{
    public Guid ClienteId { get; set; }

    public static IReadOnlyList<Opcion<Frecuencia>> Frecuencias { get; } =
    [
        new(Frecuencia.Mensual, "Mensual"),
        new(Frecuencia.Quincenal, "Quincenal (cada 15 días)"),
        new(Frecuencia.Semanal, "Semanal"),
    ];

    [ObservableProperty] public partial string Cliente { get; set; } = "";
    [ObservableProperty] public partial string Numero { get; set; } = "";
    [ObservableProperty] public partial DateTime? Fecha { get; set; } = DateTime.Today;
    [ObservableProperty] public partial string MontoTexto { get; set; } = "";
    [ObservableProperty] public partial string EntregaTexto { get; set; } = "0";
    [ObservableProperty] public partial Frecuencia Frecuencia { get; set; } = Frecuencia.Mensual;
    [ObservableProperty] public partial string CantidadTexto { get; set; } = "12";
    [ObservableProperty] public partial DateTime? PrimerVencimiento { get; set; } = DateTime.Today.AddMonths(1);
    [ObservableProperty] public partial string Observaciones { get; set; } = "";
    [ObservableProperty] public partial string Resumen { get; set; } = "";

    public ObservableCollection<CuotaPlanificadaFila> Plan { get; } = [];

    public override async Task InicializarAsync()
    {
        var c = await clientes.ObtenerAsync(ClienteId) ?? throw new ErrorDeNegocio("El cliente no existe.");
        Cliente = $"{c.Apellido}, {c.Nombre} — C.I. {c.Cedula}";
        RecalcularPlan();
    }

    // Al cambiar la fecha o la frecuencia se sugiere el primer vencimiento (un período después).
    partial void OnFechaChanged(DateTime? value) => SugerirPrimerVencimiento();
    partial void OnFrecuenciaChanged(Frecuencia value) => SugerirPrimerVencimiento();
    partial void OnMontoTextoChanged(string value) => RecalcularPlan();
    partial void OnEntregaTextoChanged(string value) => RecalcularPlan();
    partial void OnCantidadTextoChanged(string value) => RecalcularPlan();
    partial void OnPrimerVencimientoChanged(DateTime? value) => RecalcularPlan();

    private void SugerirPrimerVencimiento()
    {
        if (Fecha is { } f)
            PrimerVencimiento = PlanCuotas.PrimerVencimientoSugerido(DateOnly.FromDateTime(f), Frecuencia).ToDateTime(TimeOnly.MinValue);
    }

    private NuevaFactura? Datos()
    {
        if (Fecha is null || PrimerVencimiento is null) return null;
        if (Moneda.Parsear(MontoTexto) is not { } monto) return null;
        if (!int.TryParse(CantidadTexto, out var cantidad)) return null;
        var entrega = Moneda.Parsear(EntregaTexto) ?? 0;
        return new NuevaFactura(ClienteId, Numero, DateOnly.FromDateTime(Fecha.Value), monto, entrega, Frecuencia, cantidad,
            DateOnly.FromDateTime(PrimerVencimiento.Value), Observaciones);
    }

    private void RecalcularPlan()
    {
        Plan.Clear();
        var d = Datos();
        if (d is null || d.MontoTotal <= d.EntregaInicial || d.CantidadCuotas is < 1 or > FacturasServicio.MaximoCuotas)
        {
            Resumen = "Complete el monto y la cantidad de cuotas para ver el plan.";
            return;
        }

        var plan = PlanCuotas.Generar(d.MontoTotal - d.EntregaInicial, d.CantidadCuotas, d.Frecuencia, d.PrimerVencimiento);
        foreach (var c in plan) Plan.Add(new CuotaPlanificadaFila(c.Numero, c.Vencimiento, Moneda.Numero(c.Monto)));

        var normal = plan[0].Monto;
        var ultima = plan[^1].Monto;
        Resumen = $"Financiado {Moneda.Gs(d.MontoTotal - d.EntregaInicial)} en {d.CantidadCuotas} cuotas de {Moneda.Gs(normal)}"
                  + (ultima != normal ? $" (la última de {Moneda.Gs(ultima)})" : "") + ".";
    }

    protected override async Task GuardarCoreAsync()
    {
        var d = Datos() ?? throw new ErrorDeNegocio("Revise la fecha, el monto y la cantidad de cuotas.");
        await facturas.CrearAsync(d, sesion.UsuarioActual.NombreCompleto);
    }
}

public sealed record CuotaPlanificadaFila(int Numero, DateOnly Vencimiento, string Monto);
