using System.ComponentModel.DataAnnotations;
using BelediyeBasvuru.Core.DTOs;
using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Core.Interfaces;
using BelediyeBasvuru.Core.Sabitler;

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
    // 480: adres, veritabanında "M:101;B:1|" ön ekiyle Konum (en çok 500) sütununa yazılır (BasvuruService).
    [StringLength(BasvuruDogrulamaKurallari.EnUzunAdres, ErrorMessage = "Adres en fazla 480 karakter olabilir.")]
    public string? AdresTarifi { get; set; }

    // Haritadan (Leaflet, #22) seçilen nokta. METİN olarak alınır ve sunucuda InvariantCulture ile okunur:
    // tr-TR kültüründe "37.887" sayısı 37887 diye bağlanırdı. Boşsa mahallenin merkezi kullanılır;
    // doluysa Batman sınır kutusunda olmalıdır (FR-11).
    [StringLength(20)]
    public string? Enlem { get; set; }

    [StringLength(20)]
    public string? Boylam { get; set; }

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

public record SorguSayfasi(SorguFormu Form, BasvuruDetayDto? Sonuc, string? Mesaj,
    IReadOnlyList<BasvuruGecmisSatiri>? Gecmis = null);

/// <summary>Başvuru sahibinin (ve yetkili personelin) gördüğü ayrıntı sayfası.</summary>
public record BasvuruDetaySayfasi(BasvuruDetayDto Basvuru, IReadOnlyList<BasvuruGecmisSatiri> Gecmis);

/// <summary>Personel panelindeki "Durumu Güncelle" formu.</summary>
public class DurumFormu
{
    public int BasvuruId { get; set; }

    public int? HedefBirimId { get; set; }
    public BasvuruDurumu HedefDurum { get; set; }

    /// <summary>
    /// Personelin formu açtığında gördüğü durum (H3-K4 #38, eşzamanlı güncelleme koruması).
    /// Bu arada başka biri durumu değiştirdiyse güncelleme reddedilir; sessizce üzerine yazılmaz.
    /// </summary>
    public BasvuruDurumu? GorulenDurum { get; set; }

    [Required(ErrorMessage = "İşlem notu zorunludur.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "İşlem notu 5 ile 1000 karakter arasında olmalıdır.")]
    public string Not { get; set; } = string.Empty;
}

public record PersonelSatiri(BasvuruDetayDto Basvuru, IReadOnlyList<BasvuruDurumu> SonrakiDurumlar,
    IReadOnlyList<BasvuruGecmisSatiri> Gecmis);

public record PersonelPaneli(string BirimAdi, IReadOnlyList<PersonelSatiri> Satirlar);

/// <summary>
/// Formdaki seçim listeleri. Veri tek yerde: Core/Sabitler/BaslangicVerisi.cs (H2-K4 #28 başlangıç verisi);
/// birimler oradan migration ile veritabanına da girer. Her kategori bir birime bağlıdır (FR-30 otomatik atama).
/// </summary>
public static class PortalSecenekleri
{
    public static IReadOnlyList<Kategori> Kategoriler => BaslangicVerisi.Kategoriler;

    public static IReadOnlyList<Mahalle> Mahalleler => BaslangicVerisi.Mahalleler;

    public static bool BatmanIcindeMi(double enlem, double boylam) => BaslangicVerisi.BatmanIcindeMi(enlem, boylam);

    public static string KategoriAdi(int id) => BaslangicVerisi.KategoriAdi(id);

    /// <summary>"Fen İşleri Müdürlüğü (Yol, ...)" → "Fen İşleri Müdürlüğü"</summary>
    public static string BirimKisaAdi(int kategoriId) => KategoriAdi(kategoriId).Split(" (")[0];

    public static string BirimAdi(int? birimId) => BaslangicVerisi.BirimAdi(birimId);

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

    /// <summary>Denetim kaydındaki rolün ekran adı.</summary>
    public static string RolAdi(string rol) => rol switch
    {
        "Vatandas" => "Vatandaş",
        "BirimPersoneli" => "Birim personeli",
        "Yonetici" => "Yönetici",
        "Sistem" => "Sistem (otomatik)",
        _ => rol
    };

    /// <summary>Sorgu ekranındaki zaman çizelgesinin adımları (FR-22).</summary>
    public static readonly IReadOnlyList<BasvuruDurumu> ZamanCizelgesi =
        [BasvuruDurumu.Yeni, BasvuruDurumu.Atandi, BasvuruDurumu.Islemde, BasvuruDurumu.Cozuldu, BasvuruDurumu.Kapatildi];
}
