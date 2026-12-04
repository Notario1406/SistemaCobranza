namespace Cobranza.Core.Reglas;

public readonly record struct CuotaConSaldo(Guid CuotaId, int Numero, long Saldo);

public readonly record struct AplicacionCuota(Guid CuotaId, int Numero, long Monto);

public static class AplicacionPagos
{
    /// <summary>
    /// Reparte un pago entre las cuotas de una factura, de la más vieja a la más nueva:
    /// primero completa la cuota pendiente más antigua y lo que sobra pasa a la siguiente.
    /// Así un pago de dos cuotas juntas, o un pago parcial, se registra solo.
    /// </summary>
    /// <exception cref="InvalidOperationException">Si el monto supera lo que se debe de la factura.</exception>
    public static IReadOnlyList<AplicacionCuota> Distribuir(IEnumerable<CuotaConSaldo> cuotas, long monto)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(monto);

        var resultado = new List<AplicacionCuota>();
        var resto = monto;
        foreach (var cuota in cuotas.Where(c => c.Saldo > 0).OrderBy(c => c.Numero))
        {
            if (resto == 0) break;
            var aplicado = Math.Min(resto, cuota.Saldo);
            resultado.Add(new AplicacionCuota(cuota.CuotaId, cuota.Numero, aplicado));
            resto -= aplicado;
        }

        if (resto > 0)
        {
            var deuda = monto - resto;
            throw new InvalidOperationException(
                $"El monto supera el saldo de la factura. Lo máximo que se puede cobrar es {Formato.Moneda.Gs(deuda)}.");
        }
        return resultado;
    }
}
