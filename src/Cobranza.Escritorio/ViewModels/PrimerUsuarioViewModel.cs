using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cobranza.Datos.Servicios;

namespace Cobranza.Escritorio.ViewModels;

/// <summary>Primer uso: no hay usuarios todavía, se crea el administrador.</summary>
public partial class PrimerUsuarioViewModel(AutenticacionServicio autenticacion) : ObservableObject
{
    public event Action? Creado;

    [ObservableProperty] public partial string NombreCompleto { get; set; } = "";
    [ObservableProperty] public partial string NombreUsuario { get; set; } = "admin";
    [ObservableProperty] public partial string? Error { get; set; }

    public string Clave { get; set; } = "";
    public string RepetirClave { get; set; } = "";

    [RelayCommand]
    private async Task CrearAsync()
    {
        Error = null;
        if (Clave != RepetirClave)
        {
            Error = "Las dos claves no coinciden.";
            return;
        }
        try
        {
            await autenticacion.CrearPrimerAdministradorAsync(NombreCompleto, NombreUsuario, Clave);
            Creado?.Invoke();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            Error = ex.Message;
        }
    }
}
