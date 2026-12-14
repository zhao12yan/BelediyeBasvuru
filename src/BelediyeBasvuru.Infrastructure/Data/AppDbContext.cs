// Kullanici, Basvuru, Birim sınıfları Core projesinde; onları kullanmak için içe alıyoruz.
using BelediyeBasvuru.Core.Entities;
// IdentityDbContext (kullanıcı/rol tablolarını hazır veren DbContext) bu kütüphanede.
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
// DbContext, DbSet, ModelBuilder gibi EF Core sınıfları.
using Microsoft.EntityFrameworkCore;

// Veritabanı ile ilgili sınıflar bu ad alanında durur.
namespace BelediyeBasvuru.Infrastructure.Data;

/// <summary>
/// Uygulamanın tek veritabanı bağlamı. Identity tabloları (AspNetUsers, AspNetRoles ...)
/// IdentityDbContext'ten gelir; böylece ilk migration baştan Identity'yi içerir.
/// </summary>
// "(DbContextOptions<AppDbContext> options)" → birincil kurucu (primary constructor):
//   bağlantı ayarları (hangi veritabanı, hangi sunucu) dışarıdan, DependencyInjection.cs'ten gelir.
// ": IdentityDbContext<Kullanici>(options)" → kullanıcı tipi olarak bizim Kullanici sınıfımızı kullan.
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<Kullanici>(options)
{
    // Her DbSet veritabanında bir tabloya karşılık gelir (H1-K4, SemaV1 migration'ı).
    public DbSet<Basvuru> Basvurular => Set<Basvuru>();

    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Duyuru> Duyurular => Set<Duyuru>();
    public DbSet<Bildirim> Bildirimler => Set<Bildirim>();
    public DbSet<Birim> Birimler => Set<Birim>();

    // EF Core modeli (tablolar, sütunlar, ilişkiler) oluştururken bu metodu çağırır.
    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Önce Identity'nin kendi tablolarını tanımlaması için temel sınıfı çağırıyoruz. SİLMEYİN.
        base.OnModelCreating(builder);
        builder.Entity<Hizmet>().HasIndex(x => x.Ad).IsUnique();
        builder.Entity<Hizmet>().HasOne(x => x.Birim).WithMany().OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Hizmet>().HasData(Core.Sabitler.BaslangicVerisi.Kategoriler.Select(k => new Hizmet
        {
            Id = k.Id, Ad = k.Ad, BirimId = k.BirimId,
            HedefGun = k.Id switch { 1 => 10, 3 => 2, 4 => 5, _ => 7 }
        }));
        builder.Entity<Bildirim>().HasIndex(x => new { x.KullaniciId, x.Okundu, x.TarihUtc });
        builder.Entity<Bildirim>().HasOne<Kullanici>().WithMany().HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Basvuru>().HasOne<Hizmet>().WithMany().HasForeignKey(x => x.HizmetId);
        builder.Entity<Basvuru>().HasOne<Birim>().WithMany().HasForeignKey(x => x.BirimId);
        builder.Entity<Basvuru>().HasOne<Kullanici>().WithMany().HasForeignKey(x => x.PersonelId);
        builder.Entity<Basvuru>().Property(x => x.BirimId).IsConcurrencyToken();
        builder.Entity<Basvuru>().Property(x => x.PersonelId).IsConcurrencyToken();
        builder.Entity<Basvuru>().HasIndex(x => new { x.BirimId, x.Durum, x.OlusturulmaTarihi });
        builder.Entity<BelediyeBasvuru.Infrastructure.Kimlik.DenetimKaydi>().ToTable("DenetimKayitlari");

        // Personel ile birim arasındaki ilişki: birim silinirken personeli varsa silme engellenir.
        builder.Entity<Kullanici>()
            .HasOne(k => k.Birim)
            .WithMany(b => b.Personeller)
            .HasForeignKey(k => k.BirimId)
            .OnDelete(DeleteBehavior.Restrict);

        // Tüm IEntityTypeConfiguration<T> sınıflarını (Data/Configurations) otomatik uygular.
        // Yani her tablonun ayarını ayrı dosyaya yazarsınız, burayı değiştirmeniz gerekmez.
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
