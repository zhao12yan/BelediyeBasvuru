using System;
using BelediyeBasvuru.Core.Enums;

namespace BelediyeBasvuru.Core.DTOs
{
    /// <summary>
    /// Yeni başvuru oluştururken ön yüzden (K2) gelecek girdi modeli.
    /// </summary>
    public class BasvuruOlusturDto
    {
        public string TcKimlikNo { get; set; } = string.Empty;
        public string AdSoyad { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public string Eposta { get; set; } = string.Empty;
        public int KategoriId { get; set; }
        public string Konu { get; set; } = string.Empty;
        public string Aciklama { get; set; } = string.Empty;
        public string Adres { get; set; } = string.Empty;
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