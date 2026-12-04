using System.Globalization;

namespace Cobranza.Core.Formato;

public static class Moneda
{
    private static readonly NumberFormatInfo Guaranies = new()
    {
        NumberGroupSeparator = ".",
        NumberDecimalSeparator = ",",
        NumberDecimalDigits = 0,
    };

    /// <summary>1250000 → "Gs. 1.250.000"</summary>
    public static string Gs(long monto) =>
        monto < 0 ? $"-Gs. {(-monto).ToString("N0", Guaranies)}" : $"Gs. {monto.ToString("N0", Guaranies)}";

    /// <summary>1250000 → "1.250.000" (para columnas donde el "Gs." ya está en el título).</summary>
    public static string Numero(long monto) => monto.ToString("N0", Guaranies);

    /// <summary>
    /// Lee un monto escrito por el usuario: "1.250.000", "1250000", "Gs. 1.250.000".
    /// Devuelve null si no es un número entero válido o es negativo.
    /// </summary>
    public static long? Parsear(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        var limpio = texto.Replace("Gs", "", StringComparison.OrdinalIgnoreCase)
            .Replace(".", "").Replace(" ", "").Trim();
        return long.TryParse(limpio, NumberStyles.None, CultureInfo.InvariantCulture, out var v) ? v : null;
    }
}
