using BelediyeBasvuru.Core.Entities;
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
        // Birim 1 migration ile gelir: örnek personel hesabı (appsettings OrnekHesaplar, BirimId = 1)
        // ve mevcut veritabanlarındaki personel kayıtları FK'ye takılmasın diye.
        // Kişi 4 (H2-K4 #28 / H4-K4 #38): SRS'teki 6 birimlik seed verisi buraya eklenecek.
        builder.HasData(new Birim
        {
            Id = 1,
            Ad = "Fen İşleri Müdürlüğü",
            AktifMi = true
        });
    }
}
