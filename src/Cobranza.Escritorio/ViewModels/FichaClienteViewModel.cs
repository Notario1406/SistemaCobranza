using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cobranza.Core.Formato;
using Cobranza.Core.Modelos;
using Cobranza.Core.Reglas;
using Cobranza.Core.Seguridad;
using Cobranza.Datos.Servicios;
using Cobranza.Escritorio.Infraestructura;

namespace Cobranza.Escritorio.ViewModels;

/// <summary>Ficha del cliente: datos, facturas con su plan de cuotas, pagos y acciones de cobranza.</summary>
public partial class FichaClienteViewModel(
    ClientesServicio clientes, FacturasServicio facturas, PagosServicio pagos, Navegador navegador, Sesion sesion, Dialogos dialogos)
    : VistaBase(dialogos)
{
    public Guid ClienteId { get; set; }

    public bool PuedeEditar { get; } = sesion.Puede(Permiso.EditarCliente);
    public bool PuedeFacturar { get; } = sesion.Puede(Permiso.CargarFactura);
    public bool PuedeCobrar { get; } = sesion.Puede(Permiso.RegistrarPago);
    public bool PuedePrometer { get; } = sesion.Puede(Permiso.RegistrarPromesa);
    public bool PuedeAnular { get; } = sesion.Puede(Permiso.Anular);

    [ObservableProperty] public partial Cliente? Cliente { get; set; }
    [ObservableProperty] public partial string Nombre { get; set; } = "";
    [ObservableProperty] public partial string Direccion { get; set; } = "";
    [ObservableProperty] public partial string Situacion { get; set; } = "";
    [ObservableProperty] public partial bool EnAtraso { get; set; }
    [ObservableProperty] public partial string SaldoTotal { get; set; } = "";
    [ObservableProperty] public partial string Vencido { get; set; } = "";
    [ObservableProperty] public partial string TotalPagado { get; set; } = "";
    [ObservableProperty] public partial IReadOnlyList<FacturaFichaFila> Facturas { get; set; } = [];
    [ObservableProperty] public partial IReadOnlyList<PagoFichaFila> Pagos { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Cuotas), nameof(TituloCuotas))]
    public partial FacturaFichaFila? FacturaSeleccionada { get; set; }

    [ObservableProperty] public partial CuotaFichaFila? CuotaSeleccionada { get; set; }
    [ObservableProperty] public partial PagoFichaFila? PagoSeleccionado { get; set; }

    public IReadOnlyList<CuotaFichaFila> Cuotas => FacturaSeleccionada?.Cuotas ?? [];
    public string TituloCuotas => FacturaSeleccionada is { } f ? $"Plan de cuotas — factura {f.Numero}" : "Elija una factura para ver su plan de cuotas";

    public override Task CargarAsync() => RecargarAsync(async () =>
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var (c, listaPagos) = await clientes.FichaAsync(ClienteId);
        Cliente = c;
        Nombre = $"{c.Apellido}, {c.Nombre}";
        Direccion = string.Join(" · ", new[] { c.Direccion, c.Barrio, c.Ciudad }.Where(s => !string.IsNullOrWhiteSpace(s)));

        var vigentes = c.Facturas.Where(f => !f.EstaAnulada).ToList();
        var impagas = vigentes.SelectMany(f => f.Cuotas).Where(q => !q.EstaPagada).ToList();
        var saldo = impagas.Sum(q => q.Saldo);
        DateOnly? primera = impagas.Count > 0 ? impagas.Min(q => q.Vencimiento) : null;
        var situacion = Core.Reglas.Situacion.DeCliente(saldo, primera, hoy);
        var dias = Core.Reglas.Situacion.DiasAtraso(primera, hoy);
        Situacion = Core.Reglas.Situacion.Nombre(situacion) + (dias > 0 ? $" · {dias} días de atraso" : "");
        EnAtraso = dias > 0;
        SaldoTotal = Moneda.Gs(saldo);
        Vencido = Moneda.Gs(impagas.Where(q => q.Vencimiento < hoy).Sum(q => q.Saldo));
        TotalPagado = Moneda.Gs(listaPagos.Where(p => !p.EstaAnulado).Sum(p => p.Monto));

        var idFactura = FacturaSeleccionada?.Id;
        Facturas = c.Facturas.OrderByDescending(f => f.Fecha).Select(f => new FacturaFichaFila(f, hoy)).ToList();
        FacturaSeleccionada = Facturas.FirstOrDefault(f => f.Id == idFactura)
                              ?? Facturas.FirstOrDefault(f => !f.Anulado && f.SaldoNumero > 0) ?? Facturas.FirstOrDefault();
        Pagos = listaPagos.Select(p => new PagoFichaFila(p)).ToList();
    });

    [RelayCommand] private Task VolverAsync() => navegador.VolverAsync();

    [RelayCommand]
    private async Task EditarAsync()
    {
        if (Dialogos.EditarCliente(ClienteId) is not null) await CargarAsync();
    }

    [RelayCommand]
    private async Task NuevaFacturaAsync()
    {
        if (Dialogos.NuevaFactura(ClienteId)) await CargarAsync();
    }

    [RelayCommand]
    private async Task CobrarAsync()
    {
        var factura = FacturaSeleccionada is { Anulado: false, SaldoNumero: > 0 } f ? f.Id : (Guid?)null;
        if (Dialogos.RegistrarPago(ClienteId, factura)) await CargarAsync();
    }

    [RelayCommand]
    private async Task PromesaAsync()
    {
        var cuota = CuotaSeleccionada is { Pagada: false } q ? q.Id : (Guid?)null;
        if (Dialogos.NuevaPromesa(ClienteId, cuota)) await CargarAsync();
    }

    [RelayCommand]
    private async Task AnularFacturaAsync()
    {
        if (FacturaSeleccionada is not { Anulado: false } f) { Dialogos.Aviso("Elija una factura vigente."); return; }
        var motivo = Dialogos.PedirMotivo("Anular factura", $"Factura {f.Numero} por {f.Total}. Solo se puede anular si no tiene pagos vigentes.");
        if (motivo is null) return;
        await IntentarAsync(async () =>
        {
            await facturas.AnularAsync(f.Id, motivo, sesion.UsuarioActual.NombreCompleto);
            await CargarAsync();
        });
    }

    [RelayCommand]
    private async Task AnularPagoAsync()
    {
        if (PagoSeleccionado is not { Anulado: false } p) { Dialogos.Aviso("Elija un pago vigente en la pestaña Pagos."); return; }
        var motivo = Dialogos.PedirMotivo("Anular pago", $"Recibo {p.Recibo} por {p.Monto}. Lo cobrado vuelve a quedar pendiente en las cuotas.");
        if (motivo is null) return;
        await IntentarAsync(async () =>
        {
            await pagos.AnularAsync(p.Id, motivo, sesion.UsuarioActual.NombreCompleto);
            await CargarAsync();
        });
    }

    /// <summary>Abre WhatsApp (web o app) con un mensaje de recordatorio para el cliente.</summary>
    [RelayCommand]
    private void WhatsApp()
    {
        var numero = Busqueda.SoloDigitos(Cliente?.Whatsapp ?? Cliente?.Telefono);
        if (numero.Length < 6) { Dialogos.Aviso("El cliente no tiene un número de WhatsApp cargado."); return; }
        if (numero.StartsWith('0')) numero = "595" + numero[1..];
        var mensaje = $"Hola {Cliente!.Nombre}, le recordamos que tiene un saldo pendiente de {SaldoTotal}. ¡Muchas gracias!";
        Process.Start(new ProcessStartInfo($"https://wa.me/{numero}?text={Uri.EscapeDataString(mensaje)}") { UseShellExecute = true });
    }

    [RelayCommand]
    private void AbrirUbicacion()
    {
        if (Cliente?.UbicacionUrl is { Length: > 0 } url && Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme.StartsWith("http"))
            Process.Start(new ProcessStartInfo(uri.ToString()) { UseShellExecute = true });
        else
            Dialogos.Aviso("El cliente no tiene un link de ubicación válido.");
    }
}

public sealed class FacturaFichaFila(Factura f, DateOnly hoy)
{
    public Guid Id => f.Id;
    public string Numero => f.Numero;
    public DateOnly Fecha => f.Fecha;
    public string Total => Moneda.Numero(f.MontoTotal);
    public string Entrega => f.EntregaInicial > 0 ? Moneda.Numero(f.EntregaInicial) : "";
    public string Frecuencia => f.Frecuencia switch
    {
        Core.Modelos.Frecuencia.Semanal => "Semanal",
        Core.Modelos.Frecuencia.Quincenal => "Quincenal",
        _ => "Mensual",
    };
    public string CuotasPagadas => $"{f.Cuotas.Count(q => q.EstaPagada)} de {f.CantidadCuotas}";
    public long SaldoNumero => f.EstaAnulada ? 0 : f.Cuotas.Sum(q => q.Saldo);
    public string Saldo => Moneda.Numero(SaldoNumero);
    public bool Anulado => f.EstaAnulada;
    public string Estado => f.EstaAnulada ? $"Anulada: {f.MotivoAnulacion}" : SaldoNumero == 0 ? "Pagada" : "Vigente";

    public IReadOnlyList<CuotaFichaFila> Cuotas { get; } =
        f.Cuotas.OrderBy(q => q.Numero).Select(q => new CuotaFichaFila(q, f.EstaAnulada, hoy)).ToList();
}

public sealed class CuotaFichaFila(Cuota q, bool facturaAnulada, DateOnly hoy)
{
    private readonly EstadoCuota _estado = Situacion.DeCuota(q.Monto, q.MontoPagado, q.Vencimiento, hoy);
    private readonly Promesa? _promesa = q.Promesas.OrderByDescending(p => p.CreadaEn).FirstOrDefault();

    public Guid Id => q.Id;
    public int Numero => q.Numero;
    public DateOnly Vencimiento => q.Vencimiento;
    public string Monto => Moneda.Numero(q.Monto);
    public string Pagado => q.MontoPagado > 0 ? Moneda.Numero(q.MontoPagado) : "";
    public string Saldo => q.Saldo > 0 ? Moneda.Numero(q.Saldo) : "";
    public bool Pagada => q.EstaPagada;
    public bool Vencida => !facturaAnulada && _estado == EstadoCuota.Vencida;
    public bool Anulado => facturaAnulada;

    public string Estado => facturaAnulada ? "Anulada"
        : _estado == EstadoCuota.Vencida ? $"Vencida hace {hoy.DayNumber - q.Vencimiento.DayNumber} días"
        : Situacion.Nombre(_estado);

    public string Promesa => _promesa is null ? "" :
        Promesas.Estado(_promesa.FechaPrometida, q.EstaPagada, hoy) switch
        {
            EstadoPromesa.Cumplida => $"Cumplida ({_promesa.FechaPrometida:dd/MM})",
            EstadoPromesa.Incumplida => $"Incumplida ({_promesa.FechaPrometida:dd/MM})",
            _ => $"Para el {_promesa.FechaPrometida:dd/MM}",
        };
}

public sealed class PagoFichaFila(Pago p)
{
    public Guid Id => p.Id;
    public DateTime Fecha => p.Fecha;
    public string Recibo => p.NumeroRecibo;
    public string Factura => p.Factura?.Numero ?? "";
    public string Cuotas => string.Join(", ", p.Aplicaciones.Select(a => a.Cuota?.Numero ?? 0).Order());
    public string Monto => Moneda.Numero(p.Monto);
    public string Metodo => p.Metodo.ToString();
    public string Usuario => p.Usuario;
    public bool Anulado => p.EstaAnulado;
    public string Observacion => p.EstaAnulado ? $"ANULADO por {p.AnuladoPor}: {p.MotivoAnulacion}" : p.Observaciones ?? "";
}
