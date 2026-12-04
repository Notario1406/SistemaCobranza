namespace Cobranza.Core.Modelos;

public class Cuota
{
    public Guid Id { get; set; }
    public Guid FacturaId { get; set; }
    public Factura? Factura { get; set; }

    /// <summary>1, 2, 3... dentro de su factura.</summary>
    public int Numero { get; set; }

    public long Monto { get; set; }

    /// <summary>Suma de los pagos vigentes aplicados a esta cuota.</summary>
    public long MontoPagado { get; set; }

    public DateOnly Vencimiento { get; set; }

    public List<Promesa> Promesas { get; set; } = [];

    public long Saldo => Math.Max(0, Monto - MontoPagado);
    public bool EstaPagada => MontoPagado >= Monto;
}
