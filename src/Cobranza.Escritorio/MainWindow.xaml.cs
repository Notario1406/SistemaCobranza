using System.Windows;
using Cobranza.Escritorio.ViewModels;

namespace Cobranza.Escritorio;

public partial class MainWindow : Window
{
    public bool CerroSesion { get; private set; }

    public MainWindow(PrincipalViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        vm.CerrarSesionPedido += () =>
        {
            CerroSesion = true;
            Close();
        };
        Loaded += async (_, _) => await vm.IniciarAsync();
    }
}
