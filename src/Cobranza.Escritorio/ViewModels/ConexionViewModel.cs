using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Cobranza.Datos.Conexion;
using Microsoft.Data.SqlClient;

namespace Cobranza.Escritorio.ViewModels;

/// <summary>
/// Configura dónde está la base de datos en esta PC. Con una sola PC se elige "principal";
/// en cada PC que se agregue después se elige "adicional" y el nombre de la PC principal.
/// </summary>
public partial class ConexionViewModel : ObservableObject
{
    public event Action? Guardado;

    private readonly string _baseDeDatos;

    public ConexionViewModel(ConfiguracionConexion? actual, string? errorPrevio = null)
    {
        // En modo demo no se guarda el nombre de la base demo: el archivo es siempre de la base real.
        _baseDeDatos = actual?.BaseDeDatos is { } b && b != ConfiguracionConexion.BaseDemo ? b : ConfiguracionConexion.BaseReal;
        Mensaje = errorPrevio;
        HuboError = errorPrevio is not null;

        if (actual is null) return;

        var partes = actual.Servidor.Split('\\', 2);
        Instancia = partes.Length == 2 ? partes[1] : "";
        EsPrincipal = actual.EsPcPrincipal;
        if (!EsPrincipal) NombrePcPrincipal = partes[0];
        Usuario = actual.Usuario ?? "";
    }

    public string NombreDeEstaPc => Environment.MachineName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsAdicional))]
    public partial bool EsPrincipal { get; set; } = true;

    public bool EsAdicional
    {
        get => !EsPrincipal;
        set => EsPrincipal = !value;
    }

    [ObservableProperty] public partial string NombrePcPrincipal { get; set; } = "";
    [ObservableProperty] public partial string Instancia { get; set; } = "SQLEXPRESS";
    [ObservableProperty] public partial string Usuario { get; set; } = "";
    [ObservableProperty] public partial string? Mensaje { get; set; }
    [ObservableProperty] public partial bool HuboError { get; set; }
    [ObservableProperty] public partial bool Ocupado { get; set; }

    public string Clave { get; set; } = "";

    private string Servidor()
    {
        var pc = EsPrincipal ? "." : NombrePcPrincipal.Trim();
        return string.IsNullOrWhiteSpace(Instancia) ? pc : $@"{pc}\{Instancia.Trim()}";
    }

    private ConfiguracionConexion Armar()
    {
        if (EsAdicional && string.IsNullOrWhiteSpace(NombrePcPrincipal))
            throw new ArgumentException("Escriba el nombre de la PC principal.");

        var config = new ConfiguracionConexion
        {
            Servidor = Servidor(),
            BaseDeDatos = _baseDeDatos,
            Usuario = string.IsNullOrWhiteSpace(Usuario) ? null : Usuario.Trim(),
        };
        config.EstablecerClave(config.Usuario is null ? null : Clave);
        return config;
    }

    [RelayCommand]
    private async Task ProbarAsync() => await ProbarConexionAsync();

    private async Task<bool> ProbarConexionAsync()
    {
        Ocupado = true;
        Mensaje = "Probando conexión…";
        HuboError = false;
        try
        {
            // Se prueba contra "master" porque la primera vez la base del sistema todavía no existe.
            var cadena = new SqlConnectionStringBuilder(Armar().CadenaDeConexion()) { InitialCatalog = "master" };
            await using var conexion = new SqlConnection(cadena.ConnectionString);
            await conexion.OpenAsync();
            Mensaje = $"Conexión correcta con {Servidor()}.";
            return true;
        }
        catch (Exception ex)
        {
            HuboError = true;
            Mensaje = ex is ArgumentException ? ex.Message : $"No se pudo conectar con {Servidor()}: {ex.Message}";
            return false;
        }
        finally
        {
            Ocupado = false;
        }
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (!await ProbarConexionAsync()) return;
        try
        {
            Armar().Guardar();
            Guardado?.Invoke();
        }
        catch (Exception ex)
        {
            HuboError = true;
            Mensaje = "No se pudo guardar la configuración: " + ex.Message;
        }
    }

    /// <summary>La configuración elegida (después de que se guardó bien).</summary>
    public ConfiguracionConexion Resultado => Armar();
}
