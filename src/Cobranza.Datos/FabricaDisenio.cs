using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Cobranza.Datos;

/// <summary>Solo la usa "dotnet ef" para crear migraciones. El programa arma la conexión desde conexion.json.</summary>
public sealed class FabricaDisenio : IDesignTimeDbContextFactory<CobranzaDbContext>
{
    public CobranzaDbContext CreateDbContext(string[] args)
    {
        var opciones = new DbContextOptionsBuilder<CobranzaDbContext>()
            .UseSqlServer(@"Server=.\SQLEXPRESS;Database=Cobranza;Integrated Security=true;TrustServerCertificate=true")
            .Options;
        return new CobranzaDbContext(opciones);
    }
}
