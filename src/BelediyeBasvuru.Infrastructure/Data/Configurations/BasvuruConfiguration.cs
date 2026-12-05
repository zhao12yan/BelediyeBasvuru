
using BelediyeBasvuru.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BelediyeBasvuru.Infrastructure.Data.Configurations;

public class BasvuruConfiguration : IEntityTypeConfiguration<Basvuru>
{
    public void Configure(EntityTypeBuilder<Basvuru> builder)
    {
        builder.ToTable("Basvurular");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.TakipNo)
            .IsRequired()
            .HasMaxLength(30);

        builder.HasIndex(b => b.TakipNo)
            .IsUnique();

        builder.Property(b => b.AdSoyad)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(b => b.Telefon)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(b => b.Email)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(b => b.Baslik)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(b => b.Aciklama)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(b => b.Kategori)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(b => b.Konum)
            .HasMaxLength(500);

        builder.Property(b => b.FotografYolu)
            .HasMaxLength(500);

        builder.Property(b => b.Durum)
            .IsRequired()
            .HasMaxLength(30)
            .HasDefaultValue("Beklemede")
            // H3-K4 (#38): iyimser kilitleme. Durum değişikliği "WHERE Durum = <okunan değer>" ile yazılır;
            // iki personel aynı anda güncellerse ikincisi DbUpdateConcurrencyException alır (BasvuruService).
            .IsConcurrencyToken();

        builder.Property(b => b.OlusturulmaTarihi)
            .IsRequired();
    }
}
