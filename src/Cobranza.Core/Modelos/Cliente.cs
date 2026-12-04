namespace Cobranza.Core.Modelos;

public class Cliente
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Apellido { get; set; } = "";

    /// <summary>Cédula de identidad (única).</summary>
    public string Cedula { get; set; } = "";

    public string Telefono { get; set; } = "";
    public string? Whatsapp { get; set; }
    public string Direccion { get; set; } = "";
    public string Barrio { get; set; } = "";
    public string Ciudad { get; set; } = "";

    /// <summary>Cómo llegar: "frente a la escuela", "portón verde"...</summary>
    public string? Referencia { get; set; }

    public string? LugarTrabajo { get; set; }
    public string? TelefonoLaboral { get; set; }

    /// <summary>Link de Google Maps de la casa del cliente.</summary>
    public string? UbicacionUrl { get; set; }

    public EstadoCliente Estado { get; set; } = EstadoCliente.Activo;

    /// <summary>Cobrador que lo visita (se usa en la etapa de la app del cobrador).</summary>
    public Guid? CobradorId { get; set; }
    public Usuario? Cobrador { get; set; }

    public DateTime FechaAlta { get; set; }

    public List<Factura> Facturas { get; set; } = [];

    public string NombreCompleto => $"{Apellido}, {Nombre}";
}
