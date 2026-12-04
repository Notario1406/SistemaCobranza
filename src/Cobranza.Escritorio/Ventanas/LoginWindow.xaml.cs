using System.Windows;
using Cobranza.Escritorio.ViewModels;

namespace Cobranza.Escritorio.Ventanas;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _vm;

    public LoginWindow(LoginViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        vm.InicioCorrecto += () => DialogResult = true;
        Loaded += (_, _) => TxtUsuario.Focus();
    }

    private void TxtClave_PasswordChanged(object sender, RoutedEventArgs e) => _vm.Clave = TxtClave.Password;
}
