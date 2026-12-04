using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

/// <summary>Error que se le muestra tal cual al usuario (dato inválido, regla del negocio, etc.).</summary>
public sealed class ErrorDeNegocio(string mensaje) : Exception(mensaje);

internal static class Errores
{
    /// <summary>True si SQL Server rechazó el cambio por un índice único (dato repetido).</summary>
    public static bool EsDuplicado(DbUpdateException ex) =>
        ex.GetBaseException() is SqlException { Number: 2601 or 2627 };

    public static async Task GuardarAsync(this DbContext db, string siDuplicado, CancellationToken ct = default)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ErrorDeNegocio("Otra PC modificó estos datos al mismo tiempo. Actualice la pantalla y vuelva a intentar.");
        }
        catch (DbUpdateException ex) when (EsDuplicado(ex))
        {
            throw new ErrorDeNegocio(siDuplicado);
        }
    }
}
