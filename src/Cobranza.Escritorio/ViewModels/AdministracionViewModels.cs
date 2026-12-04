using System.Data;
using System.IO;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cobranza.Core.Formato;
using Cobranza.Core.Modelos;
using Cobranza.Core.Seguridad;
using Cobranza.Datos.Servicios;
using Cobranza.Escritorio.Infraestructura;

namespace Cobranza.Escritorio.ViewModels;

// ───────────────────────────── Cierre de caja ─────────────────────────────

public partial class CajaViewModel(CajaServicio caja, EmpresaServicio empresa, Dialogos dialogos) : VistaBase(dialogos)
{
    [ObservableProperty] public partial DateTime? Dia { get; set; } = DateTime.Today;
    [ObservableProperty] public partial IReadOnlyList<UsuarioOpcion> Usuarios { get; set; } = [];
    [ObservableProperty] public partial UsuarioOpcion? Usuario { get; set; }
    [ObservableProperty] public partial ResumenCaja? Resumen { get; set; }
    [ObservableProperty] public partial IReadOnlyList<PagoFila> Pagos { get; set; } = [];
    [ObservableProperty] public partial IReadOnlyList<string> Totales { get; set; } = [];
    [ObservableProperty] public partial string Total { get; set; } = "";
    [ObservableProperty] public partial string Recibos { get; set; } = "";
    [ObservableProperty] public partial string Faltantes { get; set; } = "";

    partial void OnDiaChanged(DateTime? value) => _ = ActualizarAsync();
    partial void OnUsuarioChanged(UsuarioOpcion? value) => _ = ActualizarAsync();

    public override Task CargarAsync() => RecargarAsync(async () =>
    {
        if (Usuarios.Count == 0)
        {
            Usuarios = await caja.UsuariosAsync();
            Usuario = Usuarios[0]; // dispara ActualizarAsync
            return;
        }
        await ActualizarCoreAsync();
    });

    [RelayCommand]
    private Task ActualizarAsync() => RecargarAsync(ActualizarCoreAsync);

    private async Task ActualizarCoreAsync()
    {
        if (Dia is null) return;
        var r = await caja.ResumenAsync(DateOnly.FromDateTime(Dia.Value), Usuario?.Id);
        Resumen = r;
        Pagos = r.Pagos.Select(p => new PagoFila(p)).ToList();
        Totales = r.PorMetodo.Select(t => $"{t.Metodo}: {Moneda.Gs(t.Total)}  ({t.Cantidad} pagos)").ToList();
        Total = Moneda.Gs(r.Total);
        Recibos = r.PrimerRecibo is null ? "Sin recibos en el día"
            : $"Recibos usados: del {r.PrimerRecibo} al {r.UltimoRecibo} · {r.CantidadVigentes} vigentes, {r.CantidadAnulados} anulados";
        Faltantes = r.RecibosFaltantes.Count == 0 ? ""
            : $"Atención: faltan en la numeración los recibos {string.Join(", ", r.RecibosFaltantes.Take(30))}"
              + (r.RecibosFaltantes.Count > 30 ? "…" : "") + ". Verifique que se cargaron todos los cobros del talonario.";
    }

    private Reporte ComoReporte()
    {
        var r = Resumen!;
        var filas = r.Pagos.Select(p => new object?[]
        {
            p.Fecha.ToString("HH:mm"), p.Recibo, p.Cliente, p.Factura, p.Metodo.ToString(),
            p.AnuladoEn is null ? p.Monto : null, p.AnuladoEn is null ? "" : "ANULADO",
        }).ToList();
        return new Reporte($"Cierre de caja {r.Dia:dd/MM/yyyy}",
            $"{Usuario?.Nombre} · {Recibos}" + (Faltantes.Length > 0 ? $" · {Faltantes}" : ""),
            [new("Hora", Ancho: 0.5), new("Recibo", Ancho: 0.7), new("Cliente", Ancho: 2), new("Factura", Ancho: 1.2),
             new("Forma"), new("Monto", true), new("Estado", Ancho: 0.8)],
            filas)
        {
            Totales = ["TOTAL", null, null, null, null, r.Total, null],
        };
    }

    [RelayCommand]
    private Task ExportarPdfAsync() => ExportarAsync("pdf");

    [RelayCommand]
    private Task ExportarExcelAsync() => ExportarAsync("xlsx");

    private Task ExportarAsync(string tipo) => IntentarAsync(async () =>
    {
        if (Resumen is null) return;
        var ruta = Dialogos.ElegirDondeGuardar($"Cierre de caja {Resumen.Dia:yyyy-MM-dd}.{tipo}",
            tipo == "pdf" ? "PDF|*.pdf" : "Excel|*.xlsx");
        if (ruta is null) return;
        var nombre = (await empresa.ObtenerAsync()).Nombre;
        if (tipo == "pdf") Exportador.Pdf(ComoReporte(), nombre, ruta);
        else Exportador.Excel(ComoReporte(), nombre, ruta);
        Dialogos.AbrirArchivo(ruta);
    });
}

// ───────────────────────────── Reportes ─────────────────────────────

public partial class ReportesViewModel(ReportesServicio reportes, EmpresaServicio empresa, Dialogos dialogos) : VistaBase(dialogos)
{
    public static IReadOnlyList<Opcion<string>> Tipos { get; } =
    [
        new("cartera", "Cartera de clientes (saldos y atrasos)"),
        new("antiguedad", "Antigüedad de la deuda (por tramos de atraso)"),
        new("cobranza", "Cobranza del período (por día y forma de pago)"),
    ];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UsaPeriodo))]
    public partial string Tipo { get; set; } = "cartera";

    [ObservableProperty] public partial DateTime? Desde { get; set; } = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
    [ObservableProperty] public partial DateTime? Hasta { get; set; } = DateTime.Today;
    [ObservableProperty] public partial Reporte? Reporte { get; set; }
    [ObservableProperty] public partial DataView? Tabla { get; set; }

    /// <summary>Columnas de montos (para alinearlas a la derecha en la vista).</summary>
    public HashSet<string> ColumnasMonto { get; } = [];

    public bool UsaPeriodo => Tipo == "cobranza";

    partial void OnTipoChanged(string value) => _ = CargarAsync();

    public override Task CargarAsync() => RecargarAsync(async () =>
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        Reporte = Tipo switch
        {
            "antiguedad" => await reportes.AntiguedadAsync(hoy),
            "cobranza" => await reportes.CobranzaAsync(
                DateOnly.FromDateTime(Desde ?? DateTime.Today), DateOnly.FromDateTime(Hasta ?? DateTime.Today)),
            _ => await reportes.CarteraAsync(hoy),
        };
        Tabla = ComoTabla(Reporte);
    });

    [RelayCommand] private Task GenerarAsync() => CargarAsync();

    private DataView ComoTabla(Reporte r)
    {
        ColumnasMonto.Clear();
        var tabla = new DataTable();
        // Nombres internos simples (c0, c1…): un título como "C.I." rompe el enlace de datos por el punto.
        foreach (var (c, i) in r.Columnas.Select((c, i) => (c, i)))
        {
            tabla.Columns.Add(new DataColumn($"c{i}", typeof(string)) { Caption = c.Titulo });
            if (c.EsMonto) ColumnasMonto.Add($"c{i}");
        }
        foreach (var fila in r.Filas.Append(r.Totales).OfType<object?[]>())
            tabla.Rows.Add(fila.Select((v, i) => (object)Exportador.Formatear(v, r.Columnas[i].EsMonto)).ToArray());
        return tabla.DefaultView;
    }

    [RelayCommand] private Task ExportarPdfAsync() => ExportarAsync("pdf");
    [RelayCommand] private Task ExportarExcelAsync() => ExportarAsync("xlsx");

    private Task ExportarAsync(string tipo) => IntentarAsync(async () =>
    {
        if (Reporte is null) return;
        var ruta = Dialogos.ElegirDondeGuardar($"{Reporte.Titulo} {DateTime.Today:yyyy-MM-dd}.{tipo}", tipo == "pdf" ? "PDF|*.pdf" : "Excel|*.xlsx");
        if (ruta is null) return;
        var nombre = (await empresa.ObtenerAsync()).Nombre;
        if (tipo == "pdf") Exportador.Pdf(Reporte, nombre, ruta);
        else Exportador.Excel(Reporte, nombre, ruta);
        Dialogos.AbrirArchivo(ruta);
    });
}

// ───────────────────────────── Usuarios ─────────────────────────────

public partial class UsuariosViewModel(UsuariosServicio usuarios, Dialogos dialogos) : VistaBase(dialogos)
{
    [ObservableProperty] public partial IReadOnlyList<UsuarioFila> Lista { get; set; } = [];
    [ObservableProperty] public partial UsuarioFila? Seleccionado { get; set; }

    public override Task CargarAsync() => RecargarAsync(async () =>
        Lista = (await usuarios.ListarAsync()).Select(u => new UsuarioFila(u)).ToList());

    [RelayCommand]
    private async Task NuevoAsync()
    {
        if (Dialogos.EditarUsuario(null)) await CargarAsync();
    }

    [RelayCommand]
    private async Task EditarAsync()
    {
        if (Seleccionado is { } u && Dialogos.EditarUsuario(u.Datos)) await CargarAsync();
    }
}

public sealed class UsuarioFila(Usuario u)
{
    public Usuario Datos => u;
    public string NombreCompleto => u.NombreCompleto;
    public string NombreUsuario => u.NombreUsuario;
    public string Rol => Permisos.Nombre(u.Rol);
    public string Estado => u.Activo ? "Activo" : "Inactivo";
    public bool Anulado => !u.Activo;
    public DateTime CreadoEn => u.CreadoEn;
}

// ───────────────────────────── Configuración ─────────────────────────────

public partial class ConfiguracionViewModel(EmpresaServicio empresa, Sesion sesion, Dialogos dialogos) : VistaBase(dialogos)
{
    [ObservableProperty] public partial string Nombre { get; set; } = "";
    [ObservableProperty] public partial string Ruc { get; set; } = "";
    [ObservableProperty] public partial string Direccion { get; set; } = "";
    [ObservableProperty] public partial string Telefono { get; set; } = "";
    [ObservableProperty] public partial byte[]? Logo { get; set; }
    [ObservableProperty] public partial BitmapImage? LogoImagen { get; set; }

    public event Action? EmpresaCambiada;

    public string Conexion => $"{(sesion.Conexion.EsPcPrincipal ? "Esta PC es la principal" : "Esta PC se conecta a la PC principal")} · " +
                              $"Servidor {sesion.Conexion.Servidor} · Base de datos {sesion.Conexion.BaseDeDatos}";
    public string ArchivoConexion => $"Configuración guardada en {Datos.Conexion.ConfiguracionConexion.RutaArchivo}";

    partial void OnLogoChanged(byte[]? value) => LogoImagen = value is null ? null : CrearImagen(value);

    public override Task CargarAsync() => RecargarAsync(async () =>
    {
        var e = await empresa.ObtenerAsync();
        Nombre = e.Nombre;
        Ruc = e.Ruc ?? "";
        Direccion = e.Direccion ?? "";
        Telefono = e.Telefono ?? "";
        Logo = e.Logo;
    });

    [RelayCommand]
    private Task GuardarAsync() => IntentarAsync(async () =>
    {
        await empresa.GuardarAsync(new Empresa { Nombre = Nombre, Ruc = Ruc, Direccion = Direccion, Telefono = Telefono, Logo = Logo });
        EmpresaCambiada?.Invoke();
        Dialogos.Info("Datos del comercio guardados.");
    });

    [RelayCommand]
    private void ElegirLogo()
    {
        if (Dialogos.ElegirImagen() is not { } ruta) return;
        var bytes = File.ReadAllBytes(ruta);
        if (bytes.Length > 1_000_000) { Dialogos.Aviso("La imagen es muy grande (máximo 1 MB)."); return; }
        Logo = bytes;
    }

    [RelayCommand] private void QuitarLogo() => Logo = null;

    [RelayCommand]
    private Task CopiaDeSeguridadAsync() => IntentarAsync(async () =>
    {
        var archivo = await empresa.CopiaDeSeguridadAsync();
        Dialogos.Info($"Copia de seguridad hecha.\n\nArchivo (en la PC principal):\n{archivo}\n\nConviene copiarlo también a un pendrive o a la nube.");
    });

    [RelayCommand]
    private void CambiarConexion()
    {
        if (sesion.ModoDemo)
        {
            Dialogos.Info("En modo demostración no se cambia la conexión. Abra el programa normal (sin --demo) para configurarla.");
            return;
        }
        var vm = new ConexionViewModel(sesion.Conexion);
        if (new Ventanas.ConexionWindow(vm) { Owner = System.Windows.Application.Current.MainWindow }.ShowDialog() == true)
            Dialogos.Info("Conexión guardada. Cierre y vuelva a abrir el programa para usarla.");
    }

    private static BitmapImage CrearImagen(byte[] bytes)
    {
        var imagen = new BitmapImage();
        using var ms = new MemoryStream(bytes);
        imagen.BeginInit();
        imagen.CacheOption = BitmapCacheOption.OnLoad;
        imagen.StreamSource = ms;
        imagen.EndInit();
        imagen.Freeze();
        return imagen;
    }
}
