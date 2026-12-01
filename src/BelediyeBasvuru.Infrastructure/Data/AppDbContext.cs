using BelediyeBasvuru.Core.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BelediyeBasvuru.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<Kullanici>(options)
{
    public DbSet<Basvuru> Basvurular => Set<Basvuru>();

    public DbSet<Birim> Birimler => Set<Birim>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Personel ile birim arasındaki ilişki
        builder.Entity<Kullanici>()
            .HasOne(k => k.Birim)
            .WithMany(b => b.Personeller)
            .HasForeignKey(k => k.BirimId)
            .OnDelete(DeleteBehavior.Restrict);

        // Entity yapılandırmalarını otomatik uygula
        builder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly
        );
    }
}