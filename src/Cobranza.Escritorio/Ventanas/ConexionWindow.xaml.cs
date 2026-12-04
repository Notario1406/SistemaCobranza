using System.Windows;
using Cobranza.Escritorio.ViewModels;

namespace Cobranza.Escritorio.Ventanas;

public partial class ConexionWindow : Window
{
    private readonly ConexionViewModel _vm;

    public ConexionWindow(ConexionViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        vm.Guardado += () => DialogResult = true;
    }

    private void TxtClave_PasswordChanged(object sender, RoutedEventArgs e) => _vm.Clave = TxtClave.Password;
}
