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
}
