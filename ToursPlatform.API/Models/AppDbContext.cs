using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ToursPlatform.Models;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<ConfiguracionAgencia> Configuraciones => Set<ConfiguracionAgencia>();
    public DbSet<Tour> Tours => Set<Tour>();
    public DbSet<ParadaRuta> Paradas => Set<ParadaRuta>();
    public DbSet<TourFoto> TourFotos => Set<TourFoto>();
    public DbSet<TourFaq> TourFaqs => Set<TourFaq>();
    public DbSet<Reserva> Reservas => Set<Reserva>();
    public DbSet<ArticuloBlog> Articulos => Set<ArticuloBlog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Tour>(e =>
        {
            e.HasIndex(t => t.Slug).IsUnique();
            e.HasIndex(t => new { t.Activo, t.Zona });
        });

        builder.Entity<Reserva>(e =>
        {
            e.HasIndex(r => r.CodigoReserva).IsUnique();
            e.HasIndex(r => r.FechaReserva).IsDescending();
            e.HasOne(r => r.Tour).WithMany(t => t.Reservas).HasForeignKey(r => r.TourId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ArticuloBlog>(e =>
        {
            e.HasIndex(a => a.Slug).IsUnique();
        });
    }
}
