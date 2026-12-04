using Cobranza.Core.Modelos;

namespace Cobranza.Core.Reglas;

public readonly record struct CuotaPlanificada(int Numero, long Monto, DateOnly Vencimiento);

public static class PlanCuotas
{
    /// <summary>
    /// Arma el plan de cuotas de una factura. Las cuotas se redondean hacia abajo al múltiplo
    /// de <paramref name="redondeo"/> (por defecto miles de guaraníes) y la diferencia va a la
    /// última cuota, así la suma cierra exacta con el monto financiado.
    /// </summary>
    public static IReadOnlyList<CuotaPlanificada> Generar(
        long montoFinanciado,
        int cantidad,
        Frecuencia frecuencia,
        DateOnly primerVencimiento,
        long redondeo = 1000)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(montoFinanciado);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cantidad);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(redondeo);

        var exacta = montoFinanciado / cantidad;
        var baseCuota = exacta / redondeo * redondeo;
        if (baseCuota == 0) baseCuota = exacta; // montos muy chicos: no redondear

        var plan = new List<CuotaPlanificada>(cantidad);
        for (var i = 0; i < cantidad; i++)
        {
            var esUltima = i == cantidad - 1;
            var monto = esUltima ? montoFinanciado - baseCuota * (cantidad - 1) : baseCuota;
            plan.Add(new CuotaPlanificada(i + 1, monto, Vencimiento(primerVencimiento, i, frecuencia)));
        }
        return plan;
    }

    /// <summary>
    /// Vencimiento de la cuota N (0 = primera). Se calcula siempre desde la primera fecha y no
    /// desde la cuota anterior, para que un mes corto no corra el día de cobro:
    /// 31/01 → 28/02 → 31/03 (y no 31/01 → 28/02 → 28/03).
    /// </summary>
    public static DateOnly Vencimiento(DateOnly primerVencimiento, int indice, Frecuencia frecuencia) =>
        frecuencia switch
        {
            Frecuencia.Semanal => primerVencimiento.AddDays(7 * indice),
            Frecuencia.Quincenal => primerVencimiento.AddDays(15 * indice),
            Frecuencia.Mensual => primerVencimiento.AddMonths(indice),
            _ => throw new ArgumentOutOfRangeException(nameof(frecuencia), frecuencia, null),
        };

    /// <summary>Primer vencimiento sugerido: un período después de la fecha de venta.</summary>
    public static DateOnly PrimerVencimientoSugerido(DateOnly fechaVenta, Frecuencia frecuencia) =>
        Vencimiento(fechaVenta, 1, frecuencia);
}
