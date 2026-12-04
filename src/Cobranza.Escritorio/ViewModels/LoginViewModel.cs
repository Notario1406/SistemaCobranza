using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cobranza.Datos.Servicios;

namespace Cobranza.Escritorio.ViewModels;

public partial class LoginViewModel(AutenticacionServicio autenticacion, Sesion sesion) : ObservableObject
{
    public event Action? InicioCorrecto;

    public bool ModoDemo => sesion.ModoDemo;
    public string AyudaDemo => $"Modo demostración: usuario \"{DatosDemo.UsuarioDemo}\", clave \"{DatosDemo.ClaveDemo}\"";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(IniciarSesionCommand))]
    public partial string NombreUsuario { get; set; } = "";

    /// <summary>La vista la pasa desde el PasswordBox (WPF no permite enlazar la clave por seguridad).</summary>
    public string Clave { get; set; } = "";

    [ObservableProperty]
    public partial string? Error { get; set; }

    [RelayCommand(CanExecute = nameof(PuedeIniciar))]
    private async Task IniciarSesionAsync()
    {
        Error = null;
        try
        {
            var usuario = await autenticacion.IniciarSesionAsync(NombreUsuario, Clave);
            if (usuario is null)
            {
                Error = "Usuario o clave incorrectos.";
                return;
            }
            sesion.Usuario = usuario;
            InicioCorrecto?.Invoke();
        }
        catch (Exception ex)
        {
            Error = "No se pudo conectar con la base de datos: " + ex.Message;
        }
    }

    private bool PuedeIniciar() => !string.IsNullOrWhiteSpace(NombreUsuario);
}
