using System;
using System.Linq;
using System.Text.RegularExpressions;
using BelediyeBasvuru.Core.DTOs;

namespace BelediyeBasvuru.Core.Enums
{
    /// <summary>
    /// H2-K3: Yeni başvuru oluşturma sırasında sunucu tarafında çalışacak zorunlu iş ve alan doğrulamaları.
    /// </summary>
    public static class BasvuruDogrulamaKurallari
    {
        // Türkiye coğrafi koordinat sınırları (yaklaşık)
        private const double MinEnlem = 35.8;
        private const double MaxEnlem = 42.2;
        private const double MinBoylam = 25.6;
        private const double MaxBoylam = 44.9;

        /// <summary>
        /// Adres tarifi üst sınırı. Adres veritabanında "M:101;B:1|" ön ekiyle Konum sütununa
        /// (en çok 500 karakter) yazıldığı için 500 değil 480.
        /// </summary>
        public const int EnUzunAdres = 480;

        public static IslemSonucu OlusturmaDtoDogrula(BasvuruOlusturDto? dto)
        {
            if (dto is null)
                return IslemSonucu.Hata("Başvuru verisi boş olamaz.");

            // 1. Kategori ve Mahalle kontrolü (Veritabanı varlık kontrolü serviste ayrıca yapılır)
            if (dto.KategoriId <= 0)
                return IslemSonucu.Hata("Geçerli bir başvuru kategorisi seçilmelidir.");

            if (dto.MahalleId <= 0)
                return IslemSonucu.Hata("Geçerli bir mahalle seçilmelidir.");

            // 2. Başlık (5 - 120 karakter)
            var baslik = dto.Baslik?.Trim() ?? string.Empty;
            if (baslik.Length < 5 || baslik.Length > 120)
                return IslemSonucu.Hata("Başvuru başlığı en az 5, en fazla 120 karakter olmalıdır.");

            // 3. Açıklama (20 - 2000 karakter)
            var aciklama = dto.Aciklama?.Trim() ?? string.Empty;
            if (aciklama.Length < 20 || aciklama.Length > 2000)
                return IslemSonucu.Hata("Başvuru açıklaması en az 20, en fazla 2000 karakter olmalıdır.");

            // 3b. Adres tarifi (isteğe bağlı, en fazla EnUzunAdres karakter)
            if ((dto.AdresTarifi?.Trim().Length ?? 0) > EnUzunAdres)
                return IslemSonucu.Hata($"Adres tarifi en fazla {EnUzunAdres} karakter olabilir.");

            // 4. Telefon kontrolü (Girilmişse Türkiye telefon formatına uygun olmalı)
            if (!string.IsNullOrWhiteSpace(dto.Telefon) && !TelefonGecerliMi(dto.Telefon))
                return IslemSonucu.Hata("Geçerli bir telefon numarası giriniz (Örn: 05XX XXX XX XX).");

            // 5. TC Kimlik No kontrolü (Girilmişse 11 hane ve algoritma doğrulaması)
            if (!string.IsNullOrWhiteSpace(dto.TcKimlikNo) && !TcKimlikGecerliMi(dto.TcKimlikNo))
                return IslemSonucu.Hata("Geçerli bir 11 haneli T.C. Kimlik Numarası giriniz.");

            // 6. Koordinat (Enlem / Boylam) tutarlılık ve sınır kontrolü
            if (dto.Enlem.HasValue ^ dto.Boylam.HasValue)
                return IslemSonucu.Hata("Konum bilgisi için enlem ve boylam birlikte gönderilmelidir.");

            if (dto.Enlem.HasValue && dto.Boylam.HasValue)
            {
                if (dto.Enlem.Value < MinEnlem || dto.Enlem.Value > MaxEnlem ||
                    dto.Boylam.Value < MinBoylam || dto.Boylam.Value > MaxBoylam)
                {
                    return IslemSonucu.Hata("Belirtilen koordinatlar Türkiye sınırları dışındadır.");
                }
            }

            // 7. KVKK Onayı
            if (!dto.KvkkOnayi)
                return IslemSonucu.Hata("Başvuru oluşturmak için KVKK aydınlatma metni onaylanmalıdır.");

            return IslemSonucu.Basari("Başvuru verileri geçerli.");
        }

        public static bool TelefonGecerliMi(string telefon)
        {
            // Boşluk, tire, parantez ve başındaki +90 / 0 karakterlerini temizle
            var rakamlar = new string(telefon.Where(char.IsDigit).ToArray());

            if (rakamlar.StartsWith("90") && rakamlar.Length == 12)
                rakamlar = rakamlar.Substring(2);
            else if (rakamlar.StartsWith("0") && rakamlar.Length == 11)
                rakamlar = rakamlar.Substring(1);

            // 10 haneli olmalı ve 5xx (GSM) veya 2xx/3xx/4xx (Sabit hat) ile başlamalı
            return rakamlar.Length == 10 && Regex.IsMatch(rakamlar, @"^[2-5]\d{9}$");
        }

        public static bool TcKimlikGecerliMi(string tc)
        {
            tc = tc.Trim();
            if (tc.Length != 11 || !tc.All(char.IsDigit) || tc[0] == '0')
                return false;

            int[] d = tc.Select(c => c - '0').ToArray();

            int tekToplam = d[0] + d[2] + d[4] + d[6] + d[8];
            int ciftToplam = d[1] + d[3] + d[5] + d[7];

            int hane10 = ((tekToplam * 7) - ciftToplam) % 10;
            if (hane10 < 0) hane10 += 10;

            int hane11 = (tekToplam + ciftToplam + d[9]) % 10;

            return d[9] == hane10 && d[10] == hane11;
        }
    }
}