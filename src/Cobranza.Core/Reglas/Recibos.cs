namespace Cobranza.Core.Reglas;

public static class Recibos
{
    private const int MaximoHuecos = 200;

    /// <summary>
    /// Números de recibo que faltan entre el menor y el mayor usados (por ejemplo 101, 102, 104 → falta 103).
    /// Sirve en el cierre de caja para detectar recibos del talonario que no se cargaron.
    /// Solo se consideran los recibos numéricos.
    /// </summary>
    public static IReadOnlyList<long> Huecos(IEnumerable<string?> numeros)
    {
        var usados = numeros
            .Select(n => long.TryParse(n?.Trim(), out var v) ? v : (long?)null)
            .OfType<long>()
            .ToHashSet();
        if (usados.Count < 2) return [];

        var huecos = new List<long>();
        for (var n = usados.Min() + 1; n < usados.Max() && huecos.Count < MaximoHuecos; n++)
            if (!usados.Contains(n)) huecos.Add(n);
        return huecos;
    }
}
