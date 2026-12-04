using CommunityToolkit.Mvvm.ComponentModel;
using Cobranza.Datos.Servicios;

namespace Cobranza.Escritorio.Infraestructura;

/// <summary>Una pantalla que se carga al entrar (o al volver a ella).</summary>
public interface ICargable
{
    Task CargarAsync();
}

/// <summary>Base de las pantallas del menú: estado de carga y manejo de errores uniforme.</summary>
public abstract partial class VistaBase(Dialogos dialogos) : ObservableObject, ICargable
{
    protected Dialogos Dialogos { get; } = dialogos;

    [ObservableProperty] public partial bool Cargando { get; set; }

    public abstract Task CargarAsync();

    /// <summary>Ejecuta una acción y muestra los errores en un mensaje en vez de cerrar el programa.</summary>
    protected async Task IntentarAsync(Func<Task> accion)
    {
        try
        {
            await accion();
        }
        catch (ErrorDeNegocio ex)
        {
            Dialogos.Aviso(ex.Message);
        }
        catch (Exception ex)
        {
            Dialogos.Error("Ocurrió un error: " + ex.GetBaseException().Message);
        }
    }

    /// <summary>Recarga la pantalla mostrando el estado "cargando".</summary>
    protected async Task RecargarAsync(Func<Task> carga)
    {
        Cargando = true;
        try { await IntentarAsync(carga); }
        finally { Cargando = false; }
    }
}

/// <summary>Opción de una lista desplegable: el valor y el texto que ve el usuario.</summary>
public sealed record Opcion<T>(T Valor, string Nombre);
