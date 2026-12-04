using System.Windows;
using Cobranza.Core.Modelos;
using Cobranza.Escritorio.Formularios;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;

namespace Cobranza.Escritorio.Infraestructura;

/// <summary>
/// Abre las ventanas de mensajes y de carga de datos. Los ViewModels las piden por acá,
/// así no dependen de las ventanas directamente.
/// </summary>
public sealed class Dialogos(IServiceProvider servicios)
{
    private const string Titulo = "Sistema de Cobranzas";

    private static Window? Duenio =>
        Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? Application.Current.MainWindow;

    public void Aviso(string mensaje) => Mensaje(mensaje, MessageBoxImage.Warning);
    public void Error(string mensaje) => Mensaje(mensaje, MessageBoxImage.Error);
    public void Info(string mensaje) => Mensaje(mensaje, MessageBoxImage.Information);

    public bool Confirmar(string mensaje) =>
        MessageBox.Show(Duenio!, mensaje, Titulo, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;

    private static void Mensaje(string mensaje, MessageBoxImage icono) =>
        MessageBox.Show(Duenio!, mensaje, Titulo, MessageBoxButton.OK, icono);

    /// <summary>Pide el motivo de una anulación. Null si se canceló.</summary>
    public string? PedirMotivo(string titulo, string detalle)
    {
        var ventana = new MotivoWindow(titulo, detalle) { Owner = Duenio, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        return ventana.ShowDialog() == true ? ventana.Motivo : null;
    }

    /// <summary>Alta (id null) o edición de un cliente. Devuelve el Id guardado o null si se canceló.</summary>
    public Guid? EditarCliente(Guid? id)
    {
        var vm = Crear<ClienteFormViewModel>();
        vm.ClienteId = id;
        return vm.Mostrar(new ClienteWindow(), Duenio) ? vm.IdGuardado : null;
    }

    public bool NuevaFactura(Guid clienteId)
    {
        var vm = Crear<FacturaFormViewModel>();
        vm.ClienteId = clienteId;
        return vm.Mostrar(new FacturaWindow(), Duenio);
    }

    public bool RegistrarPago(Guid clienteId, Guid? facturaId = null)
    {
        var vm = Crear<PagoFormViewModel>();
        vm.ClienteId = clienteId;
        vm.FacturaInicial = facturaId;
        return vm.Mostrar(new PagoWindow(), Duenio);
    }

    public bool NuevaPromesa(Guid clienteId, Guid? cuotaId = null)
    {
        var vm = Crear<PromesaFormViewModel>();
        vm.ClienteId = clienteId;
        vm.CuotaInicial = cuotaId;
        return vm.Mostrar(new PromesaWindow(), Duenio);
    }

    /// <summary>Buscador de clientes. Devuelve el elegido o null.</summary>
    public Guid? ElegirCliente(string titulo)
    {
        var vm = Crear<ElegirClienteViewModel>();
        vm.Titulo = titulo;
        return vm.Mostrar(new ElegirClienteWindow(), Duenio) ? vm.Elegido : null;
    }

    public bool EditarUsuario(Usuario? usuario)
    {
        var vm = Crear<UsuarioFormViewModel>();
        vm.Cargar(usuario);
        return vm.Mostrar(new UsuarioWindow(), Duenio);
    }

    /// <summary>Pregunta dónde guardar un archivo. Null si se canceló.</summary>
    public string? ElegirDondeGuardar(string nombreSugerido, string filtro)
    {
        var dialogo = new SaveFileDialog
        {
            FileName = nombreSugerido,
            Filter = filtro,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };
        return dialogo.ShowDialog(Duenio) == true ? dialogo.FileName : null;
    }

    public string? ElegirCarpeta(string titulo)
    {
        var dialogo = new OpenFolderDialog { Title = titulo };
        return dialogo.ShowDialog(Duenio) == true ? dialogo.FolderName : null;
    }

    public string? ElegirImagen()
    {
        var dialogo = new OpenFileDialog { Filter = "Imágenes|*.png;*.jpg;*.jpeg;*.bmp" };
        return dialogo.ShowDialog(Duenio) == true ? dialogo.FileName : null;
    }

    public void AbrirArchivo(string ruta) =>
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ruta) { UseShellExecute = true });

    private T Crear<T>() where T : notnull => servicios.GetRequiredService<T>();
}
