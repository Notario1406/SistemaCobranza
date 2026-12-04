using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using Cobranza.Datos;
using Cobranza.Datos.Conexion;
using Cobranza.Datos.Servicios;
using Cobranza.Escritorio.Formularios;
using Cobranza.Escritorio.Infraestructura;
using Cobranza.Escritorio.Ventanas;
using Cobranza.Escritorio.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cobranza.Escritorio;

/// <summary>
/// Arranque: 1) ubicar la base de datos (conexion.json), 2) crearla o actualizarla,
/// 3) crear el administrador si es el primer uso, 4) iniciar sesión, 5) pantalla principal.
/// Con "--demo" usa la base CobranzaDemo con datos inventados.
/// </summary>
public partial class App : Application
{
    private ServiceProvider? _servicios;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        ConfigurarIdioma();
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show("Ocurrió un error inesperado:\n\n" + args.Exception.Message, "Sistema de Cobranzas",
                MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        var demo = e.Args.Any(a => a.Equals("--demo", StringComparison.OrdinalIgnoreCase));

        var config = ConfiguracionConexion.Cargar();
        if (config is null && !demo)
        {
            config = PedirConexion(null, null);
            if (config is null) { Shutdown(); return; }
        }
        config ??= new ConfiguracionConexion();
        if (demo) config.BaseDeDatos = ConfiguracionConexion.BaseDemo;

        // Si no se puede conectar, se vuelve a pedir la conexión hasta que funcione o se cierre.
        while (await PrepararBaseAsync(config, demo) is { } error)
        {
            config = PedirConexion(config, error);
            if (config is null) { Shutdown(); return; }
            if (demo) config.BaseDeDatos = ConfiguracionConexion.BaseDemo;
        }

        _servicios = ConstruirServicios(config, demo);

        if (!await _servicios.GetRequiredService<AutenticacionServicio>().HayUsuariosAsync())
        {
            var primerUso = new PrimerUsuarioWindow(_servicios.GetRequiredService<PrimerUsuarioViewModel>());
            if (primerUso.ShowDialog() != true) { Shutdown(); return; }
        }

        MostrarLogin();
    }

    private void MostrarLogin()
    {
        var login = new LoginWindow(_servicios!.GetRequiredService<LoginViewModel>());
        if (login.ShowDialog() != true) { Shutdown(); return; }

        var principal = new MainWindow(_servicios!.GetRequiredService<PrincipalViewModel>());
        principal.Closed += (_, _) =>
        {
            if (principal.CerroSesion) MostrarLogin();
            else Shutdown();
        };
        MainWindow = principal;
        principal.Show();
    }

    private static ConfiguracionConexion? PedirConexion(ConfiguracionConexion? actual, string? error)
    {
        var vm = new ConexionViewModel(actual, error);
        return new ConexionWindow(vm).ShowDialog() == true ? vm.Resultado : null;
    }

    /// <summary>Crea o actualiza la base. Devuelve null si salió bien, o el mensaje de error.</summary>
    private static async Task<string?> PrepararBaseAsync(ConfiguracionConexion config, bool demo)
    {
        var espera = new Window
        {
            Title = "Sistema de Cobranzas",
            Width = 360, Height = 120,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            ResizeMode = ResizeMode.NoResize,
            WindowStyle = WindowStyle.ToolWindow,
            Content = new System.Windows.Controls.TextBlock
            {
                Text = "Conectando con la base de datos…",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                FontSize = 13,
            },
        };
        espera.Show();
        try
        {
            var opciones = new DbContextOptionsBuilder<CobranzaDbContext>().UseSqlServer(config.CadenaDeConexion()).Options;
            await Task.Run(async () =>
            {
                await using var db = new CobranzaDbContext(opciones);
                await InicializadorBase.PrepararAsync(db);
                if (demo) await DatosDemo.CargarSiEstaVaciaAsync(db, DateOnly.FromDateTime(DateTime.Today));
            });
            return null;
        }
        catch (Exception ex)
        {
            return $"No se pudo abrir la base de datos en \"{config.Servidor}\".\n{ex.GetBaseException().Message}";
        }
        finally
        {
            espera.Close();
        }
    }

    private static ServiceProvider ConstruirServicios(ConfiguracionConexion config, bool demo)
    {
        var s = new ServiceCollection();
        s.AddDbContextFactory<CobranzaDbContext>(o => o.UseSqlServer(config.CadenaDeConexion()));
        s.AddSingleton(new Sesion(config, demo));

        s.AddSingleton<Navegador>();
        s.AddSingleton<Dialogos>();

        // Servicios de datos (sin estado: cada operación abre y cierra su conexión).
        s.AddSingleton<AutenticacionServicio>();
        s.AddSingleton<CobrosServicio>();
        s.AddSingleton<EmpresaServicio>();
        s.AddSingleton<ClientesServicio>();
        s.AddSingleton<FacturasServicio>();
        s.AddSingleton<PagosServicio>();
        s.AddSingleton<PromesasServicio>();
        s.AddSingleton<CajaServicio>();
        s.AddSingleton<ReportesServicio>();
        s.AddSingleton<UsuariosServicio>();

        // Pantallas y formularios: uno nuevo cada vez que se abren.
        s.AddTransient<LoginViewModel>();
        s.AddTransient<PrimerUsuarioViewModel>();
        s.AddTransient<PrincipalViewModel>();
        s.AddTransient<CobrosViewModel>();
        s.AddTransient<ClientesViewModel>();
        s.AddTransient<FichaClienteViewModel>();
        s.AddTransient<FacturasViewModel>();
        s.AddTransient<PagosViewModel>();
        s.AddTransient<PromesasViewModel>();
        s.AddTransient<CajaViewModel>();
        s.AddTransient<ReportesViewModel>();
        s.AddTransient<UsuariosViewModel>();
        s.AddTransient<ConfiguracionViewModel>();
        s.AddTransient<ClienteFormViewModel>();
        s.AddTransient<FacturaFormViewModel>();
        s.AddTransient<PagoFormViewModel>();
        s.AddTransient<PromesaFormViewModel>();
        s.AddTransient<ElegirClienteViewModel>();
        s.AddTransient<UsuarioFormViewModel>();
        return s.BuildServiceProvider();
    }

    private static void ConfigurarIdioma()
    {
        var cultura = new CultureInfo("es-PY");
        CultureInfo.DefaultThreadCurrentCulture = cultura;
        CultureInfo.DefaultThreadCurrentUICulture = cultura;
        Thread.CurrentThread.CurrentCulture = cultura;
        Thread.CurrentThread.CurrentUICulture = cultura;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(cultura.IetfLanguageTag)));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _servicios?.Dispose();
        base.OnExit(e);
    }
}
