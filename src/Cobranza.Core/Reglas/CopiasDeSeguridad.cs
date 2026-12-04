namespace Cobranza.Core.Reglas;

/// <summary>Reglas de las copias de seguridad: cuándo hacer una, cómo se llaman y cuáles se borran.</summary>
public static class CopiasDeSeguridad
{
    /// <summary>Con el programa abierto en la PC principal, se hace una copia cada este tiempo.</summary>
    public static readonly TimeSpan Intervalo = TimeSpan.FromHours(4);

    /// <summary>Al cerrar el programa se hace una copia si la última tiene más de este tiempo.</summary>
    public static readonly TimeSpan IntervaloAlCerrar = TimeSpan.FromHours(1);

    public const int DiasPorDefecto = 30;

    /// <summary>Aunque sean viejas, siempre quedan al menos estas copias (por si el programa no se usó en un tiempo).</summary>
    public const int MinimoAConservar = 5;

    public static string NombreArchivo(string baseDeDatos, DateTime fecha) => $"{baseDeDatos}_{fecha:yyyy-MM-dd_HHmmss}.bak";

    /// <summary>Patrón de los archivos de copia de una base (para no tocar otros archivos de la carpeta).</summary>
    public static string Patron(string baseDeDatos) => $"{baseDeDatos}_*.bak";

    public static bool Corresponde(DateTime? ultima, DateTime ahora, TimeSpan intervalo) =>
        ultima is null || ahora - ultima.Value >= intervalo;

    /// <summary>
    /// Copias a borrar: las de más de <paramref name="dias"/> días, pero sin bajar nunca de
    /// <see cref="MinimoAConservar"/> copias (las más nuevas se conservan siempre).
    /// </summary>
    public static IReadOnlyList<string> ABorrar(IEnumerable<(string Ruta, DateTime Fecha)> copias, DateTime ahora, int dias)
    {
        var limite = ahora.AddDays(-Math.Max(1, dias));
        return copias
            .OrderByDescending(c => c.Fecha)
            .Skip(MinimoAConservar)
            .Where(c => c.Fecha < limite)
            .Select(c => c.Ruta)
            .ToList();
    }

    public static string Tamanio(long bytes) => bytes switch
    {
        < 1024 * 1024 => $"{Math.Max(1, bytes / 1024)} KB",
        < 1024L * 1024 * 1024 => $"{bytes / (1024d * 1024):0.0} MB",
        _ => $"{bytes / (1024d * 1024 * 1024):0.00} GB",
    };
}
