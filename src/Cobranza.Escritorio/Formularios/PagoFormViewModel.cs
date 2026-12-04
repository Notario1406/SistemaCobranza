using CommunityToolkit.Mvvm.ComponentModel;
using Cobranza.Core.Formato;
using Cobranza.Core.Modelos;
using Cobranza.Core.Reglas;
using Cobranza.Datos.Servicios;
using Cobranza.Escritorio.Infraestructura;

namespace Cobranza.Escritorio.Formularios;

/// <summary>Registrar un cobro: se elige la factura, el monto se reparte solo entre las cuotas pendientes.</summary>
public partial class PagoFormViewModel(PagosServicio pagos, ClientesServicio clientes, Sesion sesion) : FormularioBase
{
    public Guid ClienteId { get; set; }
    public Guid? FacturaInicial { get; set; }

    public static IReadOnlyList<Opcion<MetodoPago>> Metodos { get; } =
    [
        new(MetodoPago.Efectivo, "Efectivo"),
        new(MetodoPago.Transferencia, "Transferencia"),
        new(MetodoPago.Tarjeta, "Tarjeta"),
        new(MetodoPago.Giro, "Giro"),
    ];

    [ObservableProperty] public partial string Cliente { get; set; } = "";
    [ObservableProperty] public partial IReadOnlyList<FacturaConSaldo> Facturas { get; set; } = [];
    [ObservableProperty] public partial FacturaConSaldo? Factura { get; set; }
    [ObservableProperty] public partial string MontoTexto { get; set; } = "";
    [ObservableProperty] public partial MetodoPago Metodo { get; set; } = MetodoPago.Efectivo;
    [ObservableProperty] public partial string NumeroRecibo { get; set; } = "";
    [ObservableProperty] public partial DateTime? Fecha { get; set; } = DateTime.Today;
    [ObservableProperty] public partial string Observaciones { get; set; } = "";
    [ObservableProperty] public partial string Detalle { get; set; } = "";
    [ObservableProperty] public partial string Distribucion { get; set; } = "";

    public override async Task InicializarAsync()
    {
        var c = await clientes.ObtenerAsync(ClienteId) ?? throw new ErrorDeNegocio("El cliente no existe.");
        Cliente = $"{c.Apellido}, {c.Nombre} — C.I. {c.Cedula}";
        Facturas = await pagos.FacturasConSaldoAsync(ClienteId, DateOnly.FromDateTime(DateTime.Today));
        if (Facturas.Count == 0) Error = "Este cliente no tiene facturas con saldo pendiente.";
        Factura = Facturas.FirstOrDefault(f => f.FacturaId == FacturaInicial)
                  ?? Facturas.OrderByDescending(f => f.Vencido).FirstOrDefault();
    }

    partial void OnFacturaChanged(FacturaConSaldo? value)
    {
        if (value is null) { Detalle = ""; return; }
        Detalle = $"Saldo de la factura: {Moneda.Gs(value.Saldo)} · Vencido a hoy: {Moneda.Gs(value.Vencido)}";
        // Se propone cobrar lo vencido; si no hay nada vencido, la próxima cuota.
        var sugerido = value.Vencido > 0 ? value.Vencido : value.Cuotas.FirstOrDefault().Saldo;
        MontoTexto = Moneda.Numero(sugerido);
        CalcularDistribucion();
    }

    partial void OnMontoTextoChanged(string value) => CalcularDistribucion();

    private void CalcularDistribucion()
    {
        if (Factura is null || Moneda.Parsear(MontoTexto) is not { } monto || monto <= 0)
        {
            Distribucion = "";
            return;
        }
        try
        {
            var saldoPorCuota = Factura.Cuotas.ToDictionary(c => c.CuotaId, c => c.Saldo);
            var partes = AplicacionPagos.Distribuir(Factura.Cuotas, monto)
                .Select(a => $"cuota {a.Numero}: {Moneda.Gs(a.Monto)}" + (a.Monto < saldoPorCuota[a.CuotaId] ? " (parcial)" : ""));
            Distribucion = "Se aplica a " + string.Join(" · ", partes);
        }
        catch (InvalidOperationException ex)
        {
            Distribucion = ex.Message;
        }
    }

    protected override async Task GuardarCoreAsync()
    {
        if (Factura is null) throw new ErrorDeNegocio("Elija la factura.");
        if (Moneda.Parsear(MontoTexto) is not { } monto || monto <= 0) throw new ErrorDeNegocio("Escriba un monto válido.");
        if (Fecha is null) throw new ErrorDeNegocio("Elija la fecha del pago.");
        if (await pagos.ReciboUsadoAsync(NumeroRecibo))
            throw new ErrorDeNegocio($"El recibo N° {NumeroRecibo.Trim()} ya está usado en otro pago vigente.");

        // Si el pago es de hoy se guarda la hora actual; si es de otro día, al mediodía.
        var fecha = Fecha.Value.Date == DateTime.Today ? DateTime.Now : Fecha.Value.Date.AddHours(12);
        await pagos.RegistrarAsync(
            new NuevoPago(ClienteId, Factura.FacturaId, monto, Metodo, NumeroRecibo, fecha, Observaciones),
            sesion.UsuarioActual);
    }
}
