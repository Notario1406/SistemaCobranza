namespace Cobranza.Core.Modelos;

/// <summary>El cliente prometió pagar una cuota en una fecha. Se guarda el historial de promesas.</summary>
public class Promesa
{
    public Guid Id { get; set; }
    public Guid CuotaId { get; set; }
    public Cuota? Cuota { get; set; }

    public DateOnly FechaPrometida { get; set; }
    public long? MontoPrometido { get; set; }
    public string? Nota { get; set; }

    public DateTime CreadaEn { get; set; }
    public string CreadaPor { get; set; } = "";
}
