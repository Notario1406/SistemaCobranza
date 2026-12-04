namespace Cobranza.Core.Modelos;

public class Pago
{
    public Guid Id { get; set; }
    public Guid ClienteId { get; set; }
    public Guid FacturaId { get; set; }
    public Guid CuotaId { get; set; }
    public Cuota? Cuota { get; set; }

    public DateTime Fecha { get; set; }
    public long Monto { get; set; }
    public MetodoPago Metodo { get; set; } = MetodoPago.Efectivo;

    /// <summary>N° del recibo del talonario. No se puede repetir entre pagos vigentes.</summary>
    public string? NumeroRecibo { get; set; }

    public Guid UsuarioId { get; set; }
    public string Usuario { get; set; } = "";
    public string? Observaciones { get; set; }

    /// <summary>Un pago anulado no se borra: queda para control, pero deja de contar como cobrado.</summary>
    public DateTime? AnuladoEn { get; set; }
    public string? AnuladoPor { get; set; }
    public string? MotivoAnulacion { get; set; }

    public bool EstaAnulado => AnuladoEn is not null;
}
