using Cobranza.Core.Modelos;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos;

public class CobranzaDbContext(DbContextOptions<CobranzaDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Factura> Facturas => Set<Factura>();
    public DbSet<Cuota> Cuotas => Set<Cuota>();
    public DbSet<Pago> Pagos => Set<Pago>();
    public DbSet<PagoCuota> PagoCuotas => Set<PagoCuota>();
    public DbSet<Promesa> Promesas => Set<Promesa>();
    public DbSet<Empresa> Empresa => Set<Empresa>();
    public DbSet<RegistroAuditoria> Auditoria => Set<RegistroAuditoria>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Textos: por defecto 200 caracteres en vez de nvarchar(max).
        builder.Properties<string>().HaveMaxLength(200);
        // Los enums se guardan como texto para que la base se pueda leer sin el programa.
        builder.Properties<Rol>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<Frecuencia>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<EstadoCliente>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<MetodoPago>().HaveConversion<string>().HaveMaxLength(20);
        builder.Properties<AccionAuditoria>().HaveConversion<string>().HaveMaxLength(30);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<RegistroAuditoria>(e =>
        {
            e.ToTable("Auditoria");
            e.HasIndex(r => r.Fecha);
            e.HasIndex(r => r.ClienteId);
            e.Property(r => r.Detalle).HasMaxLength(2000);
            e.Property(r => r.Equipo).HasMaxLength(100);
        });

        b.Entity<Usuario>(e =>
        {
            e.Property(u => u.NombreUsuario).HasMaxLength(50);
            e.HasIndex(u => u.NombreUsuario).IsUnique();
            e.Property(u => u.ClaveHash).HasMaxLength(200);
        });

        b.Entity<Cliente>(e =>
        {
            e.Property(c => c.Cedula).HasMaxLength(20);
            e.HasIndex(c => c.Cedula).IsUnique();
            e.HasIndex(c => new { c.Apellido, c.Nombre });
            e.Property(c => c.UbicacionUrl).HasMaxLength(500);
            e.Property(c => c.Referencia).HasMaxLength(500);
            e.HasOne(c => c.Cobrador).WithMany().HasForeignKey(c => c.CobradorId).OnDelete(DeleteBehavior.Restrict);
            e.Ignore(c => c.NombreCompleto);
        });

        b.Entity<Factura>(e =>
        {
            e.Property(f => f.Numero).HasMaxLength(30);
            // El N° no se repite entre facturas vigentes; una anulada se puede volver a cargar bien.
            e.HasIndex(f => f.Numero).IsUnique().HasFilter("[AnuladaEn] IS NULL");
            e.Property(f => f.Observaciones).HasMaxLength(1000);
            e.Property(f => f.MotivoAnulacion).HasMaxLength(500);
            e.HasOne(f => f.Cliente).WithMany(c => c.Facturas).HasForeignKey(f => f.ClienteId).OnDelete(DeleteBehavior.Restrict);
            e.Ignore(f => f.MontoFinanciado);
            e.Ignore(f => f.EstaAnulada);
        });

        b.Entity<Cuota>(e =>
        {
            e.HasOne(c => c.Factura).WithMany(f => f.Cuotas).HasForeignKey(c => c.FacturaId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(c => new { c.FacturaId, c.Numero }).IsUnique();
            e.HasIndex(c => c.Vencimiento);
            // Control de concurrencia: si dos PCs cobran la misma cuota a la vez, la segunda recibe un aviso.
            e.Property<byte[]>("Version").IsRowVersion();
            e.Ignore(c => c.Saldo);
            e.Ignore(c => c.EstaPagada);
        });

        b.Entity<Pago>(e =>
        {
            e.Property(p => p.NumeroRecibo).HasMaxLength(30);
            // El N° de recibo no se repite entre pagos vigentes.
            e.HasIndex(p => p.NumeroRecibo).IsUnique().HasFilter("[AnuladoEn] IS NULL");
            e.HasIndex(p => p.Fecha);
            e.HasIndex(p => p.ClienteId);
            e.Property(p => p.Observaciones).HasMaxLength(1000);
            e.Property(p => p.MotivoAnulacion).HasMaxLength(500);
            e.HasOne(p => p.Cliente).WithMany().HasForeignKey(p => p.ClienteId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(p => p.Factura).WithMany().HasForeignKey(p => p.FacturaId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(p => p.Aplicaciones).WithOne().HasForeignKey(a => a.PagoId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Usuario>().WithMany().HasForeignKey(p => p.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.Ignore(p => p.EstaAnulado);
        });

        b.Entity<PagoCuota>(e =>
        {
            e.ToTable("PagoCuotas");
            e.HasOne(a => a.Cuota).WithMany().HasForeignKey(a => a.CuotaId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Promesa>(e =>
        {
            e.HasOne(p => p.Cuota).WithMany(c => c.Promesas).HasForeignKey(p => p.CuotaId).OnDelete(DeleteBehavior.Restrict);
            e.Property(p => p.Nota).HasMaxLength(500);
        });

        b.Entity<Empresa>(e =>
        {
            e.ToTable("Empresa");
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.CarpetaCopiaExtra).HasMaxLength(500);
            e.Property(x => x.UltimaCopiaArchivo).HasMaxLength(500);
            e.Property(x => x.UltimoErrorCopia).HasMaxLength(1000);
        });
    }
}
