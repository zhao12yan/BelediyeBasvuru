using System;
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
}