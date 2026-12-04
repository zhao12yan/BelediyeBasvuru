using BelediyeBasvuru.Core.Entities;
using BelediyeBasvuru.Core.Sabitler;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BelediyeBasvuru.Infrastructure.Data.Configurations;

/// <summary>
/// Birimler tablosu. Kullanici.BirimId bu tabloya yabancı anahtardır (FK).
/// </summary>
public class BirimConfiguration : IEntityTypeConfiguration<Birim>
{
    public void Configure(EntityTypeBuilder<Birim> builder)
    {
        // H2-K4 (#28): Birimler migration ile gelir (Birim 1 SemaV1'de, 2–5 BirimBaslangicVerisi'nde).
        // Liste tek yerde: Core/Sabitler/BaslangicVerisi.cs — başvuru formundaki kategori → birim eşlemesi de oradan okunur.
        builder.HasData(BaslangicVerisi.Birimler.Select(b => new Birim
        {
            Id = b.Id,
            Ad = b.Ad,
            AktifMi = true
        }));
    }
}
