namespace Cobranza.Core.Modelos;

/// <summary>Datos del comercio que usa el sistema. Una sola fila; se edita en Configuración.</summary>
public class Empresa
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "Mi comercio";
    public string? Ruc { get; set; }
    public string? Direccion { get; set; }
    public string? Telefono { get; set; }
    public byte[]? Logo { get; set; }

    // Copias de seguridad
    public bool CopiasAutomaticas { get; set; } = true;
    public int DiasCopias { get; set; } = Reglas.CopiasDeSeguridad.DiasPorDefecto;
    /// <summary>Carpeta extra (pendrive, disco externo u OneDrive) donde se copia cada copia. Ruta de la PC principal.</summary>
    public string? CarpetaCopiaExtra { get; set; }
    public DateTime? UltimaCopiaEn { get; set; }
    public string? UltimaCopiaArchivo { get; set; }
    /// <summary>Error o aviso de la última copia (null si salió todo bien).</summary>
    public string? UltimoErrorCopia { get; set; }
}
