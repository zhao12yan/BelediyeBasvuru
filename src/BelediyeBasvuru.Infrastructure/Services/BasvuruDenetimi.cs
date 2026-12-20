using System.Text.Json;
using System.Text.Json.Serialization;
using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Core.Interfaces;
using BelediyeBasvuru.Infrastructure.Data;
using BelediyeBasvuru.Infrastructure.Kimlik;
using Microsoft.EntityFrameworkCore;

namespace BelediyeBasvuru.Infrastructure.Services;

/// <summary>
/// IBasvuruDenetimi: başvuru olaylarını DenetimKayitlari tablosuna yazar (hesap değişiklikleriyle aynı tablo).
///   Islem = "Basvuru", HedefId = "Basvuru:{takipNo}", Eski/YeniDeger = JSON.
/// </summary>
// SINIF (class): sealed = kalıtım alınamaz. Birincil kurucu ile AppDbContext (db) alır.
// ": IBasvuruDenetimi" = IBasvuruDenetimi arayüzünü (interface) uygular.
public sealed class BasvuruDenetimi(AppDbContext db) : IBasvuruDenetimi
{
    // SABİT (const): DenetimKaydi tablosunda başvuru işlemlerini diğer işlemlerden (Duyuru/Birim/Hesap) ayırmak için etiket.
    public const string Islem = "Basvuru";

    // JSON AYARI: Durumlar sayı (0, 1, 2) değil ADIYLA ("Atandi", "Cozuldu") yazılır — veritabanında okunabilir kalır.
    private static readonly JsonSerializerOptions Json = new() { Converters = { new JsonStringEnumConverter() } };

    // YARDIMCI METOT: Takip numarasını temizleyip (Trim) büyük harfe çevirerek "Basvuru:BB-..." formatında HedefId üretir.
    private static string Hedef(string takipNo) => $"Basvuru:{takipNo.Trim().ToUpperInvariant()}";

    // METOT 1 (KAYDET): Başvuruda her durum değişikliğinde DenetimKaydi tablosuna yeni satır (audit log) yazar.
    public async Task KaydetAsync(string takipNo, string yapanId, BasvuruDurumu? eskiDurum, BasvuruDurumIzi yeni,
        string? ip, CancellationToken iptal = default)
    {
        db.Set<DenetimKaydi>().Add(new DenetimKaydi
        {
            ZamanUtc = DateTime.UtcNow,             // İşlem zamanı (UTC)
            Islem = Islem,                          // "Basvuru"
            YapanId = yapanId,                      // İşlemi yapan kullanıcının kimliği (aktör)
            HedefId = Hedef(takipNo),               // "Basvuru:..." (hangi başvuru etkilendi)
            Ip = ip,                                // İsteği atan IP adresi
            // İlk açılışta eskiDurum null ise "{}" yazılır; değilse önceki durum JSON olarak saklanır.
            EskiDeger = eskiDurum is null ? "{}" : JsonSerializer.Serialize(new { Durum = eskiDurum }, Json),
            YeniDeger = JsonSerializer.Serialize(yeni, Json) // Yeni durum ve açıklama JSON olarak saklanır.
        });
        await db.SaveChangesAsync(iptal);
    }

    // METOT 2 (GEÇMİŞ OKU): Bir başvurunun tüm durum geçmişini kronolojik sırada (Id'ye göre) okur.
    // G6 (Ortalama Çözüm) ve G9 (Yeniden Açılma) hesapları da bu tablodaki kayıtlara dayanır!
    public async Task<IReadOnlyList<BasvuruGecmisSatiri>> GecmisAsync(string takipNo, CancellationToken iptal = default)
    {
        var hedef = Hedef(takipNo);
        var satirlar = await db.Set<DenetimKaydi>()
            .AsNoTracking() // Sadece okuma yapıldığı için EF Core değişiklik takibini kapatır (performans artar).
            .Where(d => d.Islem == Islem && d.HedefId == hedef)
            .OrderBy(d => d.Id) // Eskiden yeniye sıralar.
            .Select(d => new { d.ZamanUtc, d.YeniDeger })
            .ToListAsync(iptal);

        // JSON metnini tekrar C# nesnesine (BasvuruDurumIzi) çevirir (Deserialize), null olanları OfType ile eler.
        return satirlar
            .Select(s => JsonSerializer.Deserialize<BasvuruDurumIzi>(s.YeniDeger, Json) is { } iz
                ? new BasvuruGecmisSatiri(DateTime.SpecifyKind(s.ZamanUtc, DateTimeKind.Utc), iz)
                : null)
            .OfType<BasvuruGecmisSatiri>()
            .ToList();
    }
}
