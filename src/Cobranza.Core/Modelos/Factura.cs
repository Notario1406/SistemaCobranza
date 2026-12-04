namespace Cobranza.Core.Modelos;

/// <summary>
/// Una venta a crédito. Solo se guarda el N° de comprobante, sin productos: el monto
/// de la factura ya es el precio a crédito. Si el cliente compra de nuevo, es otra factura.
/// </summary>
public class Factura
{
    public Guid Id { get; set; }
    public Guid ClienteId { get; set; }
    public Cliente? Cliente { get; set; }

    /// <summary>N° de comprobante, por ejemplo 001-001-0001234.</summary>
    public string Numero { get; set; } = "";

    public DateOnly Fecha { get; set; }

    /// <summary>Monto total de la factura en guaraníes.</summary>
    public long MontoTotal { get; set; }

    /// <summary>Entrega inicial (opcional, 0 si no hubo).</summary>
    public long EntregaInicial { get; set; }

    public Frecuencia Frecuencia { get; set; }
    public int CantidadCuotas { get; set; }
    public string? Observaciones { get; set; }

    public DateTime CreadaEn { get; set; }
    public string CreadaPor { get; set; } = "";

    /// <summary>Las facturas no se borran: se anulan con motivo. Solo si no tienen pagos vigentes.</summary>
    public DateTime? AnuladaEn { get; set; }
    public string? AnuladaPor { get; set; }
    public string? MotivoAnulacion { get; set; }

    public List<Cuota> Cuotas { get; set; } = [];

    public long MontoFinanciado => MontoTotal - EntregaInicial;
    public bool EstaAnulada => AnuladaEn is not null;
}
