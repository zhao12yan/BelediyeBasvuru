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
public sealed class BasvuruDenetimi(AppDbContext db) : IBasvuruDenetimi
{
    public const string Islem = "Basvuru";

    // Durumlar sayı değil ADIYLA yazılır ("Atandi"): denetim kaydı veritabanında okunabilir kalır.
    private static readonly JsonSerializerOptions Json = new() { Converters = { new JsonStringEnumConverter() } };

    private static string Hedef(string takipNo) => $"Basvuru:{takipNo.Trim().ToUpperInvariant()}";

    public async Task KaydetAsync(string takipNo, string yapanId, BasvuruDurumu? eskiDurum, BasvuruDurumIzi yeni,
        string? ip, CancellationToken iptal = default)
    {
        db.Set<DenetimKaydi>().Add(new DenetimKaydi
        {
            ZamanUtc = DateTime.UtcNow,
            Islem = Islem,
            YapanId = yapanId,
            HedefId = Hedef(takipNo),
            Ip = ip,
            EskiDeger = eskiDurum is null ? "{}" : JsonSerializer.Serialize(new { Durum = eskiDurum }, Json),
            YeniDeger = JsonSerializer.Serialize(yeni, Json)
        });
        await db.SaveChangesAsync(iptal);
    }

    public async Task<IReadOnlyList<BasvuruGecmisSatiri>> GecmisAsync(string takipNo, CancellationToken iptal = default)
    {
        var hedef = Hedef(takipNo);
        var satirlar = await db.Set<DenetimKaydi>()
            .AsNoTracking()
            .Where(d => d.Islem == Islem && d.HedefId == hedef)
            .OrderBy(d => d.Id)
            .Select(d => new { d.ZamanUtc, d.YeniDeger })
            .ToListAsync(iptal);

        return satirlar
            .Select(s => JsonSerializer.Deserialize<BasvuruDurumIzi>(s.YeniDeger, Json) is { } iz
                ? new BasvuruGecmisSatiri(DateTime.SpecifyKind(s.ZamanUtc, DateTimeKind.Utc), iz)
                : null)
            .OfType<BasvuruGecmisSatiri>()
            .ToList();
    }
}
