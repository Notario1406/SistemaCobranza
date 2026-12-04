using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cobranza.Datos.Servicios;

namespace Cobranza.Escritorio.Infraestructura;

/// <summary>
/// Base de las ventanas de carga de datos (cliente, factura, pago...): carga inicial, botón Guardar
/// con los errores mostrados dentro de la misma ventana, y cierre al guardar bien.
/// </summary>
public abstract partial class FormularioBase : ObservableObject
{
    public event Action<bool>? Cerrar;

    [ObservableProperty] public partial string? Error { get; set; }
    [ObservableProperty] public partial bool Ocupado { get; set; }

    public virtual Task InicializarAsync() => Task.CompletedTask;

    protected abstract Task GuardarCoreAsync();

    [RelayCommand]
    private async Task GuardarAsync()
    {
        Error = null;
        Ocupado = true;
        try
        {
            await GuardarCoreAsync();
            Cerrar?.Invoke(true);
        }
        catch (ErrorDeNegocio ex)
        {
            Error = ex.Message;
        }
        catch (Exception ex)
        {
            Error = "Ocurrió un error: " + ex.GetBaseException().Message;
        }
        finally
        {
            Ocupado = false;
        }
    }

    [RelayCommand]
    private void Cancelar() => Cerrar?.Invoke(false);

    /// <summary>Muestra la ventana del formulario y espera a que se cierre. True si se guardó.</summary>
    public bool Mostrar(Window ventana, Window? duenio)
    {
        ventana.DataContext = this;
        ventana.Owner = duenio;
        // WindowStartupLocation no se puede poner en un estilo de WPF: va acá.
        ventana.WindowStartupLocation = duenio is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        Cerrar += ok =>
        {
            if (ventana.IsVisible) ventana.DialogResult = ok;
        };
        ventana.Loaded += async (_, _) =>
        {
            try { await InicializarAsync(); }
            catch (Exception ex) { Error = ex.GetBaseException().Message; }
        };
        return ventana.ShowDialog() == true;
    }
}
