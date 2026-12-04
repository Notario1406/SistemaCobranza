using System.Windows;
using System.Windows.Input;

namespace Cobranza.Escritorio.Formularios;

// Código de las ventanas de formulario. La lógica está en sus ViewModels; acá solo lo que
// WPF obliga a hacer en la vista (foco inicial, claves de PasswordBox, doble clic).

public partial class ClienteWindow : Window
{
    public ClienteWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => Primero.Focus();
    }
}

public partial class FacturaWindow : Window
{
    public FacturaWindow() => InitializeComponent();
}

public partial class PagoWindow : Window
{
    public PagoWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => { Monto.Focus(); Monto.SelectAll(); };
    }
}

public partial class PromesaWindow : Window
{
    public PromesaWindow() => InitializeComponent();
}

public partial class ElegirClienteWindow : Window
{
    public ElegirClienteWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => Buscar.Focus();
    }

    private void Tabla_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is ElegirClienteViewModel vm && vm.Seleccionado is not null)
            vm.GuardarCommand.Execute(null);
    }
}

public partial class UsuarioWindow : Window
{
    public UsuarioWindow() => InitializeComponent();

    private void Clave_Changed(object sender, RoutedEventArgs e)
    {
        if (DataContext is not UsuarioFormViewModel vm) return;
        vm.Clave = Clave.Password;
        vm.RepetirClave = Repetir.Password;
    }
}

public partial class MotivoWindow : Window
{
    public string Motivo => TxtMotivo.Text.Trim();

    public MotivoWindow(string titulo, string detalle)
    {
        InitializeComponent();
        Title = titulo;
        TxtTitulo.Text = titulo;
        TxtDetalle.Text = detalle;
        Loaded += (_, _) => TxtMotivo.Focus();
    }

    private void Aceptar_Click(object sender, RoutedEventArgs e)
    {
        if (Motivo.Length < 3)
        {
            TxtError.Text = "Escriba el motivo.";
            return;
        }
        DialogResult = true;
    }
}
