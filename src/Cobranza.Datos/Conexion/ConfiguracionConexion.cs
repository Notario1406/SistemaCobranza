using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace Cobranza.Datos.Conexion;

/// <summary>
/// Dónde está la base de datos. Se guarda en cada PC en
/// C:\ProgramData\SistemaCobranza\conexion.json (fuera del repositorio).
/// - PC principal: Servidor = ".\SQLEXPRESS" (la base está en la misma PC).
/// - PC adicional: Servidor = "NOMBRE-PC-PRINCIPAL\SQLEXPRESS".
/// Así el sistema funciona con 1, 2 o las PCs que hagan falta.
/// </summary>
public sealed class ConfiguracionConexion
{
    public const string ServidorLocal = @".\SQLEXPRESS";
    public const string BaseReal = "Cobranza";
    public const string BaseDemo = "CobranzaDemo";

    public string Servidor { get; set; } = ServidorLocal;
    public string BaseDeDatos { get; set; } = BaseReal;

    /// <summary>Vacío = autenticación de Windows. Si no, usuario de SQL Server.</summary>
    public string? Usuario { get; set; }

    /// <summary>Clave del usuario de SQL Server, cifrada con DPAPI (solo se descifra en esta PC).</summary>
    public string? ClaveCifrada { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool EsPcPrincipal =>
        Servidor.StartsWith(@".\", StringComparison.Ordinal) ||
        Servidor.StartsWith(@"(local)", StringComparison.OrdinalIgnoreCase) ||
        Servidor.StartsWith(@"localhost", StringComparison.OrdinalIgnoreCase) ||
        Servidor.StartsWith(Environment.MachineName + @"\", StringComparison.OrdinalIgnoreCase);

    public static string Carpeta =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "SistemaCobranza");

    public static string RutaArchivo => Path.Combine(Carpeta, "conexion.json");

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    /// <summary>Lee la configuración de esta PC, o null si todavía no se configuró.</summary>
    public static ConfiguracionConexion? Cargar()
    {
        if (!File.Exists(RutaArchivo)) return null;
        try
        {
            return JsonSerializer.Deserialize<ConfiguracionConexion>(File.ReadAllText(RutaArchivo));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public void Guardar()
    {
        Directory.CreateDirectory(Carpeta);
        File.WriteAllText(RutaArchivo, JsonSerializer.Serialize(this, Json));
    }

    [SupportedOSPlatform("windows")]
    public void EstablecerClave(string? clave) =>
        ClaveCifrada = string.IsNullOrEmpty(clave)
            ? null
            : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(clave), null, DataProtectionScope.LocalMachine));

    [SupportedOSPlatform("windows")]
    private string? ObtenerClave() =>
        ClaveCifrada is null
            ? null
            : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(ClaveCifrada), null, DataProtectionScope.LocalMachine));

    [SupportedOSPlatform("windows")]
    public string CadenaDeConexion()
    {
        var cadena = new SqlConnectionStringBuilder
        {
            DataSource = Servidor,
            InitialCatalog = BaseDeDatos,
            TrustServerCertificate = true, // red local sin certificado propio
            ConnectTimeout = 8,
            ApplicationName = "SistemaCobranza",
        };
        if (string.IsNullOrWhiteSpace(Usuario))
        {
            cadena.IntegratedSecurity = true;
        }
        else
        {
            cadena.UserID = Usuario;
            cadena.Password = ObtenerClave() ?? "";
        }
        return cadena.ConnectionString;
    }
}
