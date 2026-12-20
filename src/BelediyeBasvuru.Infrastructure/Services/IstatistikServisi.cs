using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Core.Interfaces;
using BelediyeBasvuru.Core.Sabitler;

namespace BelediyeBasvuru.Infrastructure.Services;

/// <summary>
/// H4-K5 (#41): Yönetim panelinin G1–G5 göstergeleri GERÇEK başvurulardan hesaplanır
/// (tanımlar: docs/analiz/gostergeler.md). Kaynak IBasvuruService'tir: şu an bellek içi Mock,
/// Kişi 3'ün EF Core servisi (#30) DI'da yerini alınca bu sınıf DEĞİŞMEDEN veritabanı verisini sayar.
/// </summary>
// SINIF (class): sealed = bu sınıftan kalıtım (miras) alınamaz.
// Parantez içi = Birincil Kurucu (Primary Constructor): basvurular DI ile dışarıdan gelen nesne, db opsiyonel.
// ": IIstatistikServisi" = bu sınıfın IIstatistikServisi ARAYÜZÜNÜ (interface) uyguladığını gösterir.
public sealed class IstatistikServisi(IBasvuruService basvurular, Data.AppDbContext? db = null) : IIstatistikServisi
{
    // ALAN (field) / DİZİ (array) — fonksiyon değildir!
    // private = sadece bu sınıftan erişilir, static = sınıfa ait tek kopya, readonly = sonradan değiştirilemez.
    private static readonly BasvuruDurumu[] AcikDurumlar = [BasvuruDurumu.Yeni, BasvuruDurumu.Atandi, BasvuruDurumu.Islemde];

    // METOT (fonksiyon): Asenkron olarak IstatistikOzeti nesnesi döndürür.
    public Task<IstatistikOzeti> OzetGetirAsync()
    {
        var hepsi = basvurular.TumBasvurulariGetir(); // Arayüz üzerinden tüm başvuruları çeker.
        var bugun = TurkiyeGunu(DateTime.UtcNow);     // UTC zamanı Türkiye gününe (UTC+3) çevirir.

        // G1 (Açık Başvuru): Çözüldü / Kapatıldı / Reddedildi DIŞINDAKİLER.
        // Count(...) = LINQ metodu, "b => ..." = Lambda ifadesi (b: listedeki her bir başvuru nesnesi).
        var acik = hepsi.Count(b => AcikDurumlar.Contains(b.Durum));

        // G2 (Bugünkü Yeni Başvuru): Türkiye saatine göre bugün oluşturulanlar.
        var bugunku = hepsi.Count(b => TurkiyeGunu(b.OlusturmaTarihi) == bugun);

        // G3 (Durum Dağılımı): Her durum (adı enum'la birebir), sıfır olanlar da listede — grafik sabit kalsın.
        // Select(...) = her durum için "new DurumAdedi(...)" ile yeni NESNE üretir, ToList() listeye çevirir.
        var durumlar = Enum.GetValues<BasvuruDurumu>()
            .Select(d => new DurumAdedi(d.ToString(), hepsi.Count(b => b.Durum == d)))
            .ToList();

        // G4 (Kategori Dağılımı): Başlangıç verisindeki veya veritabanındaki (db.Hizmetler) her kategori.
        var kaynak = db == null ? BaslangicVerisi.Kategoriler :
            db.Hizmetler.OrderBy(k => k.Id).Select(k => new Kategori(k.Id, k.Ad, k.BirimId)).ToList();
        // k.Ad.Split(" (")[0] -> Kategori isminde parantez varsa " (" yerinden bölüp sadece ilk kısmı alır (grafikte kısa görünsün diye).
        // hepsi.Count(b => b.KategoriId == k.Id) -> Her kategoride kaç başvuru olduğunu sayıp new KategoriAdedi(...) nesnesi üretir.
        var kategoriler = kaynak
            .Select(k => new KategoriAdedi(k.Ad.Split(" (")[0], hepsi.Count(b => b.KategoriId == k.Id)))
            .ToList();

        // G5 (Son 7 Gün Trendi): Eskiden yeniye. Enumerable.Range(0, 7) -> 0'dan 6'ya sayılar üretir.
        var trend = Enumerable.Range(0, 7)
            .Select(i => bugun.AddDays(i - 6))
            .Select(g => new GunlukAdet(g, hepsi.Count(b => TurkiyeGunu(b.OlusturmaTarihi) == g)))
            .ToList();

        // "new IstatistikOzeti(...)" -> Tüm sonuçları tutan NESNE burada oluşturulup döndürülür.
        return Task.FromResult(new IstatistikOzeti(acik, bugunku, durumlar, kategoriler, trend));
    }

    // ALAN (field): Türkiye saat dilimi nesnesini bir kez hesaplayıp bellekte tutar.
    private static readonly TimeZoneInfo Turkiye = TurkiyeSaatDilimi();

    // YARDIMCI METOT (fonksiyon): Tek satırlık (=> expression-bodied) yazım; UTC'yi Türkiye tarihine çevirir.
    private static DateOnly TurkiyeGunu(DateTime utc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Turkiye));

    // YARDIMCI METOT (fonksiyon): Linux ("Europe/Istanbul") ve Windows ("Turkey Standard Time") uyumlu saat dilimi bulur.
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
