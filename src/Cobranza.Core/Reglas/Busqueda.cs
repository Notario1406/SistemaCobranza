using System.Globalization;
using System.Text;

namespace Cobranza.Core.Reglas;

/// <summary>
/// Búsqueda "como la escribe la gente": sin importar mayúsculas, tildes, orden de las palabras,
/// ni puntos o espacios en cédulas y teléfonos. "gimenez juan", "2935707" y "0978713334"
/// encuentran a "Giménez, Juan" con C.I. "2.935.707" y teléfono "0978 713 334".
/// </summary>
public static class Busqueda
{
    /// <summary>Cada palabra de la consulta tiene que aparecer en alguno de los campos.</summary>
    public static bool Coincide(string? consulta, params string?[] campos)
    {
        if (string.IsNullOrWhiteSpace(consulta)) return true;

        var texto = Normalizar(string.Join(" | ", campos));
        var digitos = string.Join(" | ", campos.Select(SoloDigitos));

        foreach (var palabra in Normalizar(consulta).Split([' ', ','], StringSplitOptions.RemoveEmptyEntries))
        {
            if (texto.Contains(palabra, StringComparison.Ordinal)) continue;

            // Números (cédula, teléfono, N° de factura o recibo): se comparan solo los dígitos.
            if (EsNumero(palabra) && SoloDigitos(palabra) is { Length: > 0 } d && digitos.Contains(d, StringComparison.Ordinal))
                continue;

            return false;
        }
        return true;
    }

    /// <summary>Minúsculas y sin tildes: "Giménez Núñez" → "gimenez nunez".</summary>
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        var descompuesto = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(descompuesto.Length);
        foreach (var c in descompuesto)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    public static string SoloDigitos(string? texto) =>
        texto is null ? "" : new string(texto.Where(char.IsAsciiDigit).ToArray());

    private static bool EsNumero(string palabra) =>
        palabra.All(c => char.IsAsciiDigit(c) || c is '.' or '-' or '/' or '(' or ')' or '+');
}
