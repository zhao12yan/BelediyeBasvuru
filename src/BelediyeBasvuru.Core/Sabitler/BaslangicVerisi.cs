namespace BelediyeBasvuru.Core.Sabitler;

/// <summary>Belediye müdürlüğü (birim) başlangıç kaydı.</summary>
public sealed record BirimTanimi(int Id, string Ad);

/// <summary>Başvuru kategorisi ve başvurunun otomatik atanacağı birim.</summary>
public sealed record Kategori(int Id, string Ad, int BirimId);

/// <summary>Mahalle / ilçe merkezi ve haritada başlangıç noktası (WGS84).</summary>
public sealed record Mahalle(int Id, string Ad, double Enlem, double Boylam);

/// <summary>
/// H2-K4 (#28) başlangıç verisi — TEK KAYNAK.
///   • Birimler: BirimConfiguration.HasData ile veritabanına migration olarak girer (BirimBaslangicVerisi).
///   • Kategoriler: başvuru formundaki seçim listesi + kategori → birim otomatik atama eşlemesi (FR-30).
///   • Mahalleler: formdaki mahalle listesi + haritanın başlangıç noktası; konum Batman sınır kutusunda olmalı (FR-11).
/// Kategoriler K2'nin (Süleyman) portal tasarımındaki müdürlük listesiyle aynıdır.
/// Kişi 3 (#30) gerçek servisi yazarken Basvuru.Kategori alanına Kategori.Ad yazılır; Id'ler değişmemelidir.
/// </summary>
public static class BaslangicVerisi
{
    public static readonly IReadOnlyList<BirimTanimi> Birimler =
    [
        new(1, "Fen İşleri Müdürlüğü"),
        new(2, "Park ve Bahçeler Müdürlüğü"),
        new(3, "Temizlik İşleri Müdürlüğü"),
        new(4, "Su ve Kanalizasyon (BATUSKİ)"),
        new(5, "Zabıta Müdürlüğü"),
    ];

    public static readonly IReadOnlyList<Kategori> Kategoriler =
    [
        new(1, "Fen İşleri Müdürlüğü (Yol, Kaldırım, Asfalt)", 1),
        new(2, "Park ve Bahçeler Müdürlüğü (Yeşil Alan, Ağaç, Park Bakımı)", 2),
        new(3, "Temizlik İşleri Müdürlüğü (Çöp Yığınları, Konteyner, İlaçlama)", 3),
        new(4, "BATUSKİ (Su Kaçağı, Kanalizasyon Arızaları, Su Kesintisi)", 4),
        new(5, "Zabıta Müdürlüğü (Kaldırım İşgali, Gürültü, Etiket Kontrolü)", 5),
    ];

    public static readonly IReadOnlyList<Mahalle> Mahalleler =
    [
        new(101, "Batman Merkez - Bahçelievler Mahallesi", 37.887, 41.128),
        new(102, "Batman Merkez - Kültür Mahallesi", 37.892, 41.135),
        new(103, "Batman Merkez - Gültepe Mahallesi", 37.901, 41.145),
        new(104, "Batman Merkez - Belde Mahallesi", 37.896, 41.150),
        new(105, "Kozluk İlçe Merkezi", 38.161, 41.488),
        new(106, "Sason İlçe Merkezi", 38.328, 41.417),
        new(107, "Beşiri İlçe Merkezi", 37.788, 41.296),
        new(108, "Hasankeyf İlçe Merkezi", 37.713, 41.411),
        new(109, "Gercüş İlçe Merkezi", 37.570, 41.380),
    ];

    /// <summary>Batman il sınırını kabaca kapsayan kutu (FR-11). Harita da bu kutunun dışına çıkmaz.</summary>
    public const double EnGuney = 37.4, EnKuzey = 38.6, EnBati = 40.8, EnDogu = 41.9;

    public static bool BatmanIcindeMi(double enlem, double boylam) =>
        enlem is >= EnGuney and <= EnKuzey && boylam is >= EnBati and <= EnDogu;

    public static string KategoriAdi(int id) => Kategoriler.FirstOrDefault(k => k.Id == id)?.Ad ?? "Diğer";

    public static string BirimAdi(int? birimId) =>
        birimId is null ? "Birim ataması bekleniyor"
        : Birimler.FirstOrDefault(b => b.Id == birimId)?.Ad ?? $"Birim {birimId}";
}
