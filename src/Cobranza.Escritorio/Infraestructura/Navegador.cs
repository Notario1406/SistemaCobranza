using Cobranza.Escritorio.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Cobranza.Escritorio.Infraestructura;

/// <summary>Cambia la pantalla que se ve en la ventana principal y recuerda de dónde se vino (para "Volver").</summary>
public sealed class Navegador(IServiceProvider servicios)
{
    private readonly Stack<object> _historial = new();

    /// <summary>La ventana principal se engancha acá para mostrar la pantalla nueva.</summary>
    public Action<object>? AlNavegar { get; set; }

    public object? Actual { get; private set; }

    public bool PuedeVolver => _historial.Count > 0;

    /// <summary>Va a una sección del menú (borra el historial).</summary>
    public Task IrAAsync(Type tipoPantalla)
    {
        _historial.Clear();
        return MostrarAsync(servicios.GetRequiredService(tipoPantalla));
    }

    public Task AbrirFichaAsync(Guid clienteId)
    {
        var ficha = servicios.GetRequiredService<FichaClienteViewModel>();
        ficha.ClienteId = clienteId;
        if (Actual is not null) _historial.Push(Actual);
        return MostrarAsync(ficha);
    }

    public Task VolverAsync() =>
        _historial.TryPop(out var anterior) ? MostrarAsync(anterior) : Task.CompletedTask;

    public void Reiniciar()
    {
        _historial.Clear();
        Actual = null;
        AlNavegar = null;
    }

    private async Task MostrarAsync(object pantalla)
    {
        Actual = pantalla;
        AlNavegar?.Invoke(pantalla);
        if (pantalla is ICargable cargable) await cargable.CargarAsync();
    }
}
