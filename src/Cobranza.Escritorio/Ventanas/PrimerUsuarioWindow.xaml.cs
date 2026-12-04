using System.Windows;
using Cobranza.Escritorio.ViewModels;

namespace Cobranza.Escritorio.Ventanas;

public partial class PrimerUsuarioWindow : Window
{
    private readonly PrimerUsuarioViewModel _vm;

    public PrimerUsuarioWindow(PrimerUsuarioViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        vm.Creado += () =>
        {
            MessageBox.Show(this, "Administrador creado. Ahora inicie sesión con ese usuario.", "Listo",
                MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        };
        Loaded += (_, _) => TxtNombre.Focus();
    }

    private void Clave_Changed(object sender, RoutedEventArgs e)
    {
        _vm.Clave = TxtClave.Password;
        _vm.RepetirClave = TxtRepetir.Password;
    }
}
