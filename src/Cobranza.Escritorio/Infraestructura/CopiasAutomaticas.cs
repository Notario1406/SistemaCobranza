using System.Windows.Threading;
using Cobranza.Core.Reglas;
using Cobranza.Datos.Servicios;

namespace Cobranza.Escritorio.Infraestructura;

/// <summary>
/// Copias de seguridad automáticas en la PC principal: cada 4 horas mientras el programa
/// está abierto, y una más al cerrarlo. En las otras PCs y en modo demostración no hace nada.
/// </summary>
public sealed class CopiasAutomaticas(CopiasServicio copias, EmpresaServicio empresa, Sesion sesion)
{
    private readonly DispatcherTimer _reloj = new() { Interval = TimeSpan.FromMinutes(30) };
    private bool _iniciado;

    /// <summary>Texto para la barra de estado y si es un error. Lo usa la ventana principal.</summary>
    public Action<string, bool>? AlCambiarEstado { get; set; }

    private bool Activas => copias.EsPcPrincipal && !sesion.ModoDemo;

    public void Iniciar()
    {
        if (!_iniciado)
        {
            _reloj.Tick += async (_, _) => await RevisarAsync(CopiasDeSeguridad.Intervalo);
            _iniciado = true;
        }
        _ = MostrarEstadoAsync();
        if (!Activas) return;
        _reloj.Start();
        _ = RevisarAsync(CopiasDeSeguridad.Intervalo);
    }

    public void Detener() => _reloj.Stop();

    /// <summary>Al cerrar el programa: copia final si la última tiene más de una hora.</summary>
    public async Task AlCerrarAsync()
    {
        Detener();
        if (!Activas) return;
        try
        {
            if (await copias.CorrespondeAsync(CopiasDeSeguridad.IntervaloAlCerrar))
                await copias.HacerAsync(automatica: true);
        }
        catch (Exception)
        {
            // El error ya quedó anotado (auditoría y Configuración); no se frena el cierre del programa.
        }
    }

    private async Task RevisarAsync(TimeSpan intervalo)
    {
        try
        {
            if (await copias.CorrespondeAsync(intervalo))
                await copias.HacerAsync(automatica: true);
        }
        catch (Exception)
        {
            // Queda anotado en la base; abajo se muestra el aviso.
        }
        await MostrarEstadoAsync();
    }

    public async Task MostrarEstadoAsync()
    {
        try
        {
            var e = await empresa.ObtenerAsync();
            if (e.UltimoErrorCopia is { } error)
                AlCambiarEstado?.Invoke("⚠ Copia de seguridad: " + error + " (ver Configuración)", true);
            else if (e.UltimaCopiaEn is { } ultima)
                AlCambiarEstado?.Invoke("Última copia de seguridad: " + Cuando(ultima), false);
            else
                AlCambiarEstado?.Invoke(Activas && e.CopiasAutomaticas ? "Todavía no hay copias de seguridad" : "", false);
        }
        catch (Exception)
        {
            // Sin conexión un instante: se mostrará en la próxima revisión.
        }
    }

    private static string Cuando(DateTime fecha) =>
        fecha.Date == DateTime.Today ? $"hoy {fecha:HH:mm}"
        : fecha.Date == DateTime.Today.AddDays(-1) ? $"ayer {fecha:HH:mm}"
        : $"{fecha:dd/MM/yyyy HH:mm}";
}
