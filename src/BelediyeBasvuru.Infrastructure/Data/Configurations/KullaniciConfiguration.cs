
using BelediyeBasvuru.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BelediyeBasvuru.Infrastructure.Data.Configurations;

public class KullaniciConfiguration : IEntityTypeConfiguration<Kullanici>
{
    public void Configure(EntityTypeBuilder<Kullanici> builder)
    {
        builder.ToTable("AspNetUsers");

        builder.Property(k => k.AdSoyad)
            .IsRequired()
            .HasMaxLength(150);

        builder.HasIndex(k => k.AdSoyad);
    }
}
