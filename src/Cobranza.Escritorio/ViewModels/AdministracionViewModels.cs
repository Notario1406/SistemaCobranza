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

public partial class ConfiguracionViewModel(
    EmpresaServicio empresa, CopiasServicio copias, CopiasAutomaticas automaticas, Sesion sesion, Dialogos dialogos) : VistaBase(dialogos)
{
    [ObservableProperty] public partial string Nombre { get; set; } = "";
    [ObservableProperty] public partial string Ruc { get; set; } = "";
    [ObservableProperty] public partial string Direccion { get; set; } = "";
    [ObservableProperty] public partial string Telefono { get; set; } = "";
    [ObservableProperty] public partial byte[]? Logo { get; set; }
    [ObservableProperty] public partial BitmapImage? LogoImagen { get; set; }

    // Copias de seguridad
    [ObservableProperty] public partial bool CopiasActivas { get; set; }
    [ObservableProperty] public partial string DiasCopias { get; set; } = "";
    [ObservableProperty] public partial string CarpetaExtra { get; set; } = "";
    [ObservableProperty] public partial string UltimaCopia { get; set; } = "";
    [ObservableProperty] public partial string ErrorCopia { get; set; } = "";
    [ObservableProperty] public partial bool HaciendoCopia { get; set; }

    public bool EsPcPrincipal => sesion.Conexion.EsPcPrincipal;
    public string CarpetaCopias => CopiasServicio.Carpeta;
    public string ExplicacionCopias => sesion.ModoDemo
        ? "En modo demostración no se hacen copias automáticas."
        : EsPcPrincipal
            ? $"Con el programa abierto se hace una copia cada {Core.Reglas.CopiasDeSeguridad.Intervalo.TotalHours:0} horas y otra al cerrarlo. Se guardan en {CopiasServicio.Carpeta}."
            : "Las copias automáticas las hace la PC principal. Desde esta PC se puede hacer una copia manual.";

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
        MostrarCopias(e);
    });

    private void MostrarCopias(Empresa e)
    {
        CopiasActivas = e.CopiasAutomaticas;
        DiasCopias = e.DiasCopias.ToString();
        CarpetaExtra = e.CarpetaCopiaExtra ?? "";
        UltimaCopia = e.UltimaCopiaEn is { } fecha
            ? $"Última copia: {fecha:dd/MM/yyyy HH:mm} · {e.UltimaCopiaArchivo}"
            : "Todavía no se hizo ninguna copia.";
        ErrorCopia = e.UltimoErrorCopia ?? "";
    }

    [RelayCommand]
    private Task GuardarCopiasAsync() => IntentarAsync(async () =>
    {
        if (!int.TryParse(DiasCopias, out var dias)) throw new ErrorDeNegocio("Escriba la cantidad de días (un número).");
        await copias.ConfigurarAsync(CopiasActivas, dias, CarpetaExtra);
        Dialogos.Info("Configuración de copias guardada.");
        await automaticas.MostrarEstadoAsync();
    });

    [RelayCommand]
    private void ElegirCarpetaExtra()
    {
        if (Dialogos.ElegirCarpeta("Carpeta extra para las copias (pendrive, disco externo u OneDrive)") is { } carpeta)
            CarpetaExtra = carpeta;
    }

    [RelayCommand] private void QuitarCarpetaExtra() => CarpetaExtra = "";

    [RelayCommand]
    private void AbrirCarpetaCopias()
    {
        if (Directory.Exists(CopiasServicio.Carpeta)) Dialogos.AbrirArchivo(CopiasServicio.Carpeta);
        else Dialogos.Aviso("Todavía no hay copias en esta PC.");
    }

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
    private async Task CopiaDeSeguridadAsync()
    {
        HaciendoCopia = true;
        try
        {
            await IntentarAsync(async () =>
            {
                var r = await copias.HacerAsync(automatica: false);
                var tamanio = r.Bytes is { } b ? $" ({Core.Reglas.CopiasDeSeguridad.Tamanio(b)})" : "";
                var avisos = r.Avisos.Count > 0 ? "\n\nAtención: " + string.Join("\n", r.Avisos) : "";
                Dialogos.Info($"Copia de seguridad hecha{tamanio}.\n\nArchivo (en la PC principal):\n{r.Archivo}{avisos}");
            });
        }
        finally
        {
            HaciendoCopia = false;
            MostrarCopias(await empresa.ObtenerAsync());
            await automaticas.MostrarEstadoAsync();
        }
    }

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

// ───────────────────────────── Auditoría ─────────────────────────────

public partial class AuditoriaViewModel(AuditoriaServicio auditoria, EmpresaServicio empresa, Dialogos dialogos)
    : ListadoBase<AuditoriaFila>(dialogos)
{
    private const string TodosLosUsuarios = "Todos los usuarios";

    /// <summary>0 = todas las acciones; si no, el número de <see cref="AccionAuditoria"/>.</summary>
    public static IReadOnlyList<Opcion<int>> Acciones { get; } =
        [new(0, "Todas las acciones"), .. Enum.GetValues<AccionAuditoria>().Select(a => new Opcion<int>((int)a, Core.Modelos.Acciones.Nombre(a)))];

    [ObservableProperty] public partial DateTime? Desde { get; set; } = DateTime.Today.AddDays(-7);
    [ObservableProperty] public partial DateTime? Hasta { get; set; } = DateTime.Today;
    [ObservableProperty] public partial IReadOnlyList<string> Usuarios { get; set; } = [TodosLosUsuarios];
    [ObservableProperty] public partial string Usuario { get; set; } = TodosLosUsuarios;
    [ObservableProperty] public partial int Accion { get; set; }

    partial void OnDesdeChanged(DateTime? value) => _ = CargarAsync();
    partial void OnHastaChanged(DateTime? value) => _ = CargarAsync();
    partial void OnUsuarioChanged(string value) => Refrescar();
    partial void OnAccionChanged(int value) => Refrescar();

    public override Task CargarAsync() => RecargarAsync(async () =>
    {
        if (Desde is null || Hasta is null) return;
        var registros = await auditoria.ListarAsync(DateOnly.FromDateTime(Desde.Value), DateOnly.FromDateTime(Hasta.Value));
        var elegido = Usuario;
        Usuarios = [TodosLosUsuarios, .. registros.Select(r => r.Usuario).Distinct().Order()];
        Usuario = Usuarios.Contains(elegido) ? elegido : TodosLosUsuarios;
        Reemplazar(registros.Select(r => new AuditoriaFila(r)));
    });

    protected override bool Filtrar(AuditoriaFila f) =>
        (Usuario == TodosLosUsuarios || f.Usuario == Usuario) &&
        (Accion == 0 || (int)f.Datos.Accion == Accion) &&
        Core.Reglas.Busqueda.Coincide(Busqueda, f.Usuario, f.Equipo, f.Accion, f.Detalle);

    protected override string ArmarPie(IReadOnlyList<AuditoriaFila> v) =>
        $"{v.Count} registros" + (Filas.Count >= AuditoriaServicio.Maximo ? $" · se muestran los últimos {AuditoriaServicio.Maximo:N0}: acorte las fechas" : "");

    [RelayCommand] private Task ExportarExcelAsync() => ExportarAsync("xlsx");
    [RelayCommand] private Task ExportarPdfAsync() => ExportarAsync("pdf");

    private Task ExportarAsync(string tipo) => IntentarAsync(async () =>
    {
        var visibles = Lista.Cast<AuditoriaFila>().ToList();
        if (visibles.Count == 0) { Dialogos.Aviso("No hay registros para exportar."); return; }
        var reporte = new Reporte(
            "Auditoría",
            $"Del {Desde:dd/MM/yyyy} al {Hasta:dd/MM/yyyy}" + (Usuario != TodosLosUsuarios ? $" · {Usuario}" : ""),
            [new("Fecha y hora", Ancho: 1.3), new("Usuario", Ancho: 1.3), new("PC"), new("Acción", Ancho: 1.3), new("Detalle", Ancho: 5)],
            visibles.Select(f => new object?[] { f.Fecha.ToString("dd/MM/yyyy HH:mm"), f.Usuario, f.Equipo, f.Accion, f.Detalle }).ToList());
        var ruta = Dialogos.ElegirDondeGuardar($"Auditoría {DateTime.Today:yyyy-MM-dd}.{tipo}", tipo == "pdf" ? "PDF|*.pdf" : "Excel|*.xlsx");
        if (ruta is null) return;
        var nombre = (await empresa.ObtenerAsync()).Nombre;
        if (tipo == "pdf") Exportador.Pdf(reporte, nombre, ruta);
        else Exportador.Excel(reporte, nombre, ruta);
        Dialogos.AbrirArchivo(ruta);
    });
}

public sealed class AuditoriaFila(RegistroAuditoria r)
{
    public RegistroAuditoria Datos => r;
    public DateTime Fecha => r.Fecha;
    public string Usuario => r.Usuario;
    public string Equipo => r.Equipo;
    public string Accion => Acciones.Nombre(r.Accion);
    public string Detalle => r.Detalle;
    /// <summary>Anulaciones, ingresos fallidos, cambios de usuarios y copias fallidas se resaltan.</summary>
    public bool Delicada => Acciones.EsDelicada(r.Accion);
}
