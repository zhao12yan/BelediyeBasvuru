using System.ComponentModel.DataAnnotations;
using BelediyeBasvuru.Core.DTOs;
using BelediyeBasvuru.Core.Enums;

namespace BelediyeBasvuru.Web.Models;

/// <summary>
/// K2 (Süleyman Aydoğdu) portal tasarımındaki 4 adımlı başvuru formu.
/// Doğrulama hem tarayıcıda (wwwroot/js/portal.js) hem burada yapılır; esas olan sunucudur (FR-12).
/// </summary>
public class BasvuruFormu
{
    // Adım 1: Kategori & Detay
    // int? + Required: boş seçim "The value '' is invalid" yerine Türkçe mesaj versin diye.
    [Display(Name = "Başvuru Kategorisi")]
    [Required(ErrorMessage = "Lütfen geçerli bir başvuru kategorisi seçiniz.")]
    public int? KategoriId { get; set; }

    [Display(Name = "Başvuru Başlığı")]
    [Required(ErrorMessage = "Başlık zorunludur.")]
    [StringLength(120, MinimumLength = 5, ErrorMessage = "Başlık 5 ile 120 karakter arasında olmalıdır.")]
    public string Baslik { get; set; } = string.Empty;

    [Display(Name = "Başvuru Detayı / Açıklama")]
    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [StringLength(2000, MinimumLength = 20, ErrorMessage = "Açıklama 20 ile 2000 karakter arasında olmalıdır.")]
    public string Aciklama { get; set; } = string.Empty;

    // Adım 2: Konum
    [Display(Name = "Mahalle / Bölge")]
    [Required(ErrorMessage = "Lütfen bağlı mahalle/ilçe bilgisini seçiniz.")]
    public int? MahalleId { get; set; }

    [Display(Name = "Açık Adres / Cadde ve Sokak Tarifi")]
    [StringLength(500, ErrorMessage = "Adres en fazla 500 karakter olabilir.")]
    public string? AdresTarifi { get; set; }

    // Enlem/Boylam formdan ALINMAZ: sunucu seçilen mahallenin merkezini kullanır (FR-11, Batman sınır kutusu).
    // Böylece "37.887" gibi ondalıklar tr-TR kültüründe yanlış okunmaz ve konum elle değiştirilemez.
    // Haritadan nokta seçimi (Leaflet) eklenince buraya iki alan + sunucuda BatmanIcindeMi kontrolü gelir.

    [Display(Name = "Cep Telefonu")]
    [Required(ErrorMessage = "Cep telefonu zorunludur.")]
    [RegularExpression(@"^05\d{9}$", ErrorMessage = "Cep telefonunu 05XXXXXXXXX biçiminde, 11 hane yazınız.")]
    public string Telefon { get; set; } = string.Empty;

    // Adım 3: Fotoğraflar (isteğe bağlı, en fazla 3, JPG/PNG/WebP, dosya başına 5 MB — FR-13)
    public List<IFormFile> Fotograflar { get; set; } = new();

    // Adım 4: Onay
    [Display(Name = "KVKK onayı")]
    [Range(typeof(bool), "true", "true", ErrorMessage = "Devam etmek için KVKK onayını kabul etmeniz gerekmektedir.")]
    public bool KvkkOnayi { get; set; }
}

/// <summary>Girişsiz takip sorgusu (FR-20): takip numarası + kayıtlı telefonun son 4 hanesi.</summary>
public class SorguFormu
{
    [Display(Name = "Takip Numarası")]
    [Required(ErrorMessage = "Takip numarası zorunludur.")]
    [RegularExpression(@"^\s*[Bb][Ll][Dd]-\d{4}-\d{6}-\d\s*$", ErrorMessage = "Takip numarası BLD-2026-000123-7 biçiminde olmalıdır.")]
    public string TakipNo { get; set; } = string.Empty;

    [Display(Name = "Telefonun son 4 hanesi")]
    [Required(ErrorMessage = "Telefonun son 4 hanesi zorunludur.")]
    [RegularExpression(@"^\d{4}$", ErrorMessage = "Telefonun son 4 hanesini yazınız.")]
    public string TelefonSon4 { get; set; } = string.Empty;
}

public record SorguSayfasi(SorguFormu Form, BasvuruDetayDto? Sonuc, string? Mesaj);

/// <summary>Personel panelindeki "Durumu Güncelle" formu.</summary>
public class DurumFormu
{
    public int BasvuruId { get; set; }

    public BasvuruDurumu HedefDurum { get; set; }

    [Required(ErrorMessage = "İşlem notu zorunludur.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "İşlem notu 5 ile 1000 karakter arasında olmalıdır.")]
    public string Not { get; set; } = string.Empty;
}

public record PersonelSatiri(BasvuruDetayDto Basvuru, IReadOnlyList<BasvuruDurumu> SonrakiDurumlar);

public record PersonelPaneli(string BirimAdi, IReadOnlyList<PersonelSatiri> Satirlar);

public record Kategori(int Id, string Ad, int? BirimId);

public record Mahalle(int Id, string Ad, double Enlem, double Boylam);

/// <summary>
/// Formdaki seçim listeleri (Süleyman'ın portal tasarımından). Kategori → birim eşlemesi burada.
/// Kişi 4 (H2-K4 #28): Birim/kategori/mahalle seed verisi veritabanına gelince bu liste oradan okunur.
/// Şimdilik yalnız Birim 1 (Fen İşleri) veritabanında var; diğer kategorilerin başvuruları
/// birim kuyruğunda "Yeni" olarak bekler (SRS FR-31).
/// </summary>
public static class PortalSecenekleri
{
    public static readonly IReadOnlyList<Kategori> Kategoriler =
    [
        new(1, "Fen İşleri Müdürlüğü (Yol, Kaldırım, Asfalt)", 1),
        new(2, "Park ve Bahçeler Müdürlüğü (Yeşil Alan, Ağaç, Park Bakımı)", null),
        new(3, "Temizlik İşleri Müdürlüğü (Çöp Yığınları, Konteyner, İlaçlama)", null),
        new(4, "BATUSKİ (Su Kaçağı, Kanalizasyon Arızaları, Su Kesintisi)", null),
        new(5, "Zabıta Müdürlüğü (Kaldırım İşgali, Gürültü, Etiket Kontrolü)", null),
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

    /// <summary>Batman il sınırını kabaca kapsayan kutu (FR-11: konum Batman sınır kutusu içinde olmalı).</summary>
    public static bool BatmanIcindeMi(double enlem, double boylam) =>
        enlem is >= 37.4 and <= 38.6 && boylam is >= 40.8 and <= 41.9;

    public static string KategoriAdi(int id) => Kategoriler.FirstOrDefault(k => k.Id == id)?.Ad ?? "Diğer";

    /// <summary>"Fen İşleri Müdürlüğü (Yol, ...)" → "Fen İşleri Müdürlüğü"</summary>
    public static string BirimKisaAdi(int kategoriId) => KategoriAdi(kategoriId).Split(" (")[0];

    public static string MahalleAdi(int id) => Mahalleler.FirstOrDefault(m => m.Id == id)?.Ad ?? "-";
}

/// <summary>Durumların ekranda görünen adı ve rozet rengi (tek yerde).</summary>
public static class DurumGorunumu
{
    public static string Ad(BasvuruDurumu durum) => durum switch
    {
        BasvuruDurumu.Yeni => "Yeni (Birim Bekliyor)",
        BasvuruDurumu.Atandi => "Birime Atandı",
        BasvuruDurumu.Islemde => "İşlemde",
        BasvuruDurumu.Cozuldu => "Çözüldü",
        BasvuruDurumu.Kapatildi => "Kapatıldı",
        BasvuruDurumu.Reddedildi => "Reddedildi",
        _ => durum.ToString()
    };

    public static string Rozet(BasvuruDurumu durum) => durum switch
    {
        BasvuruDurumu.Yeni => "bg-secondary",
        BasvuruDurumu.Atandi => "bg-primary",
        BasvuruDurumu.Islemde => "bg-warning text-dark",
        BasvuruDurumu.Cozuldu => "bg-success",
        BasvuruDurumu.Kapatildi => "bg-dark",
        BasvuruDurumu.Reddedildi => "bg-danger",
        _ => "bg-light text-dark"
    };

    /// <summary>Sorgu ekranındaki zaman çizelgesinin adımları (FR-22).</summary>
    public static readonly IReadOnlyList<BasvuruDurumu> ZamanCizelgesi =
        [BasvuruDurumu.Yeni, BasvuruDurumu.Atandi, BasvuruDurumu.Islemde, BasvuruDurumu.Cozuldu, BasvuruDurumu.Kapatildi];
}
