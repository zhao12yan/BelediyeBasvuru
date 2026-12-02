using System;
using System.Collections.Generic;
using BelediyeBasvuru.Core.Enums;

namespace BelediyeBasvuru.Core.DTOs
{
    /// <summary>
    /// Yeni başvuru oluştururken ön yüzden (K2) gelecek girdi modeli.
    /// </summary>
    public class BasvuruOlusturDto
    {
        // Oturum açan vatandaştan veya formdan opsiyonel olarak gelir
        public string? TcKimlikNo { get; set; }
        public string? AdSoyad { get; set; }
        public string? Telefon { get; set; }
        public string? Eposta { get; set; }

        // Adım 1: Kategori & Detay
        public int KategoriId { get; set; }
        public string Baslik { get; set; } = string.Empty;      // 5 - 120 karakter
        public string Aciklama { get; set; } = string.Empty;    // 20 - 2000 karakter

        // Adım 2: Konum & Harita
        public int MahalleId { get; set; }
        public string? AdresTarifi { get; set; }
        public double? Enlem { get; set; }
        public double? Boylam { get; set; }

        // Adım 4: Onay
        public bool KvkkOnayi { get; set; }
    }

    /// <summary>
    /// Başvuru listeleme ve detay ekranlarına dönecek çıktı modeli.
    /// </summary>
    public class BasvuruDetayDto
    {
        public int Id { get; set; }
        public string TakipNo { get; set; } = string.Empty;
        public string TcKimlikNo { get; set; } = string.Empty;
        public string AdSoyad { get; set; } = string.Empty;
        public int KategoriId { get; set; }
        public int MahalleId { get; set; }
        public string? AdresTarifi { get; set; }
        public double? Enlem { get; set; }
        public double? Boylam { get; set; }
        public int? BirimId { get; set; }
        public int? AtananPersonelId { get; set; }
        public string Konu { get; set; } = string.Empty;
        public string Aciklama { get; set; } = string.Empty;
        public BasvuruDurumu Durum { get; set; }
        public DateTime OlusturmaTarihi { get; set; }
        public DateTime? GuncellemeTarihi { get; set; }
    }

    /// <summary>
    /// Durum güncelleme, başka birime yönlendirme ve itiraz işlemleri için girdi modeli.
    /// </summary>
    public class DurumGuncelleDto
    {
        public int BasvuruId { get; set; }
        public BasvuruDurumu HedefDurum { get; set; }
        public KullaniciRolu IslemYapanRol { get; set; }
        public int? HedefBirimId { get; set; }
        public string? Gerekce { get; set; }
    }

    /// <summary>
    /// Servis işlemlerinin başarılı olup olmadığını ve hata/bilgi mesajını dönen standart sonuç modeli.
    /// </summary>
    public class IslemSonucu
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; } = string.Empty;

        public static IslemSonucu Basari(string mesaj = "İşlem başarılı.")
            => new() { Basarili = true, Mesaj = mesaj };

        public static IslemSonucu Hata(string mesaj)
            => new() { Basarili = false, Mesaj = mesaj };
    }

    /// <summary>
    /// H4-K3: Takip numarası + telefon son 4 hane doğrulamasıyla yapılan anonim sorgularda
    /// kişisel verileri en aza indirerek dönen güvenli çıktı modeli.
    /// </summary>
    public class AnonimTakipSonucuDto
    {
        public string TakipNo { get; set; } = string.Empty;
        public string Konu { get; set; } = string.Empty;
        public int KategoriId { get; set; }
        public int? BirimId { get; set; }
        public BasvuruDurumu Durum { get; set; }
        public DateTime OlusturmaTarihi { get; set; }
        public DateTime? GuncellemeTarihi { get; set; }
        public List<BasvuruHareketDto> DurumGecmisi { get; set; } = new();
    }

    /// <summary>
    /// H4-K3: Başvurunun durum değişiklik geçmişi kaydı.
    /// </summary>
    public class BasvuruHareketDto
    {
        public BasvuruDurumu? EskiDurum { get; set; }
        public BasvuruDurumu YeniDurum { get; set; }
        public KullaniciRolu IslemYapanRol { get; set; }
        public int? HedefBirimId { get; set; }
        public string? Gerekce { get; set; }
        public DateTime IslemTarihi { get; set; }
    }

    /// <summary>
    /// H4-K3: Vatandaşın "Başvurularım" ekranı için sayfalama ve filtreleme girdisi.
    /// </summary>
    public class BasvurularimFiltreDto
    {
        public BasvuruDurumu? Durum { get; set; }
        public DateTime? BaslangicTarihi { get; set; }
        public DateTime? BitisTarihi { get; set; }
        public int Sayfa { get; set; } = 1;
        public int SayfaBoyutu { get; set; } = 10;
    }

    /// <summary>
    /// H4-K3: Sayfalanmış "Başvurularım" liste sonucu.
    /// </summary>
    public class SayfaliBasvuruSonucuDto
    {
        public List<BasvuruDetayDto> Kayitlar { get; set; } = new();
        public int ToplamKayit { get; set; }
        public int Sayfa { get; set; }
        public int SayfaBoyutu { get; set; }
        public int ToplamSayfa => SayfaBoyutu <= 0 ? 0 : (int)Math.Ceiling((double)ToplamKayit / SayfaBoyutu);
    }

    /// <summary>
    /// H4-K3: Sahiplik kontrolünden geçen vatandaşa dönen tam başvuru detayı ve durum geçmişi.
    /// </summary>
    public class VatandasBasvuruDetayDto
    {
        public BasvuruDetayDto Basvuru { get; set; } = new();
        public List<BasvuruHareketDto> DurumGecmisi { get; set; } = new();
    }
}