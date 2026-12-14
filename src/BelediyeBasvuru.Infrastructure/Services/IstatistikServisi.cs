using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Core.Interfaces;
using BelediyeBasvuru.Core.Sabitler;

namespace BelediyeBasvuru.Infrastructure.Services;

/// <summary>
/// H4-K5 (#41): Yönetim panelinin G1–G5 göstergeleri GERÇEK başvurulardan hesaplanır
/// (tanımlar: docs/analiz/gostergeler.md). Kaynak IBasvuruService'tir: şu an bellek içi Mock,
/// Kişi 3'ün EF Core servisi (#30) DI'da yerini alınca bu sınıf DEĞİŞMEDEN veritabanı verisini sayar.
/// </summary>
public sealed class IstatistikServisi(IBasvuruService basvurular, Data.AppDbContext? db = null) : IIstatistikServisi
{
    private static readonly BasvuruDurumu[] AcikDurumlar = [BasvuruDurumu.Yeni, BasvuruDurumu.Atandi, BasvuruDurumu.Islemde];

    public Task<IstatistikOzeti> OzetGetirAsync()
    {
        var hepsi = basvurular.TumBasvurulariGetir();
        var bugun = TurkiyeGunu(DateTime.UtcNow);

        // G1: Çözüldü / Kapatıldı / Reddedildi DIŞINDAKİLER.
        var acik = hepsi.Count(b => AcikDurumlar.Contains(b.Durum));

        // G2: Türkiye saatine göre bugün oluşturulanlar.
        var bugunku = hepsi.Count(b => TurkiyeGunu(b.OlusturmaTarihi) == bugun);

        // G3: Her durum (adı enum'la birebir), sıfır olanlar da listede — grafik sabit kalsın.
        var durumlar = Enum.GetValues<BasvuruDurumu>()
            .Select(d => new DurumAdedi(d.ToString(), hepsi.Count(b => b.Durum == d)))
            .ToList();

        // G4: Başlangıç verisindeki her kategori.
        var kaynak = db == null ? BaslangicVerisi.Kategoriler :
            db.Hizmetler.OrderBy(k => k.Id).Select(k => new Kategori(k.Id, k.Ad, k.BirimId)).ToList();
        var kategoriler = kaynak
            .Select(k => new KategoriAdedi(k.Ad.Split(" (")[0], hepsi.Count(b => b.KategoriId == k.Id)))
            .ToList();

        // G5: Son 7 gün (eskiden yeniye).
        var trend = Enumerable.Range(0, 7)
            .Select(i => bugun.AddDays(i - 6))
            .Select(g => new GunlukAdet(g, hepsi.Count(b => TurkiyeGunu(b.OlusturmaTarihi) == g)))
            .ToList();

        return Task.FromResult(new IstatistikOzeti(acik, bugunku, durumlar, kategoriler, trend));
    }

    private static readonly TimeZoneInfo Turkiye = TurkiyeSaatDilimi();

    private static DateOnly TurkiyeGunu(DateTime utc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Turkiye));

    private static TimeZoneInfo TurkiyeSaatDilimi()
    {
        foreach (var ad in new[] { "Europe/Istanbul", "Turkey Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(ad); }
            catch (TimeZoneNotFoundException) { }
        }
        return TimeZoneInfo.CreateCustomTimeZone("UTC+3", TimeSpan.FromHours(3), "UTC+3", "UTC+3");
    }
}
