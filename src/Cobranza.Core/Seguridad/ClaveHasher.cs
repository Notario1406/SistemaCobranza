using System.Security.Cryptography;

namespace Cobranza.Core.Seguridad;

/// <summary>
/// Guarda las claves con PBKDF2-SHA256 y sal aleatoria. Formato: "v1.iteraciones.sal.hash" (Base64).
/// Así, aunque alguien copie la base de datos, no puede leer las claves.
/// </summary>
public static class ClaveHasher
{
    private const int Iteraciones = 210_000;
    private const int TamanoSal = 16;
    private const int TamanoHash = 32;

    public static string Hashear(string clave)
    {
        ArgumentException.ThrowIfNullOrEmpty(clave);
        var sal = RandomNumberGenerator.GetBytes(TamanoSal);
        var hash = Rfc2898DeriveBytes.Pbkdf2(clave, sal, Iteraciones, HashAlgorithmName.SHA256, TamanoHash);
        return $"v1.{Iteraciones}.{Convert.ToBase64String(sal)}.{Convert.ToBase64String(hash)}";
    }

    public static bool Verificar(string clave, string guardado)
    {
        if (string.IsNullOrEmpty(clave) || string.IsNullOrEmpty(guardado)) return false;

        var partes = guardado.Split('.');
        if (partes.Length != 4 || partes[0] != "v1" || !int.TryParse(partes[1], out var iteraciones)) return false;

        try
        {
            var sal = Convert.FromBase64String(partes[2]);
            var esperado = Convert.FromBase64String(partes[3]);
            var hash = Rfc2898DeriveBytes.Pbkdf2(clave, sal, iteraciones, HashAlgorithmName.SHA256, esperado.Length);
            return CryptographicOperations.FixedTimeEquals(hash, esperado);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
