using BelediyeBasvuru.Core.DTOs;
using BelediyeBasvuru.Core.Enums;

namespace BelediyeBasvuru.Core.Enums
{
    public static class BasvuruGecisKurallari
    {
        /// <summary>
        /// İki durum arasında genel olarak geçiş izni olup olmadığını kontrol eder.
        /// </summary>
        public static bool GecisIzinliMi(BasvuruDurumu mevcutDurum, BasvuruDurumu hedefDurum)
        {
            return (mevcutDurum, hedefDurum) switch
            {
                (BasvuruDurumu.Yeni, BasvuruDurumu.Atandi) => true,
                (BasvuruDurumu.Yeni, BasvuruDurumu.Reddedildi) => true,   // Geçersiz/spam başvuru (yalnızca Yönetici)

                (BasvuruDurumu.Atandi, BasvuruDurumu.Islemde) => true,
                (BasvuruDurumu.Atandi, BasvuruDurumu.Atandi) => true,     // Başka birime yönlendirme
                (BasvuruDurumu.Atandi, BasvuruDurumu.Reddedildi) => true,

                (BasvuruDurumu.Islemde, BasvuruDurumu.Cozuldu) => true,
                (BasvuruDurumu.Islemde, BasvuruDurumu.Atandi) => true,    // Başka birime yönlendirme
                (BasvuruDurumu.Islemde, BasvuruDurumu.Reddedildi) => true,

                (BasvuruDurumu.Cozuldu, BasvuruDurumu.Kapatildi) => true,
                (BasvuruDurumu.Cozuldu, BasvuruDurumu.Islemde) => true,   // İtiraz (Yeniden açma)

                _ => false
            };
        }

        /// <summary>
        /// Eski ad; K5 testleri (#63) bu adı kullanıyor. GecisIzinliMi ile aynı işi yapar.
        /// </summary>
        public static bool GecisGecerliMi(BasvuruDurumu mevcutDurum, BasvuruDurumu hedefDurum)
            => GecisIzinliMi(mevcutDurum, hedefDurum);

        /// <summary>
        /// Durum geçişini rol, hedef birim ve gerekçe kurallarıyla birlikte doğrular.
        /// </summary>
        public static IslemSonucu GecisiDogrula(
            BasvuruDurumu mevcutDurum,
            int? mevcutBirimId,
            DurumGuncelleDto dto)
        {
            if (!GecisIzinliMi(mevcutDurum, dto.HedefDurum))
            {
                return IslemSonucu.Hata($"'{mevcutDurum}' durumundan '{dto.HedefDurum}' durumuna geçiş yasaktır.");
            }

            bool gerekceBos = string.IsNullOrWhiteSpace(dto.Gerekce);

            // 1. Yeni -> Atandi (İlk atama)
            if (mevcutDurum == BasvuruDurumu.Yeni && dto.HedefDurum == BasvuruDurumu.Atandi)
            {
                if (dto.IslemYapanRol != KullaniciRolu.Sistem && dto.IslemYapanRol != KullaniciRolu.Yonetici)
                    return IslemSonucu.Hata("İlk atama işlemini yalnızca Sistem veya Yönetici yapabilir.");

                if (dto.HedefBirimId is null || dto.HedefBirimId <= 0)
                    return IslemSonucu.Hata("Atama işlemi için geçerli bir hedef birim belirtilmelidir.");

                return IslemSonucu.Basari();
            }

            // 2. Başka Birime Yönlendirme (Atandi -> Atandi veya Islemde -> Atandi)
            if ((mevcutDurum == BasvuruDurumu.Atandi || mevcutDurum == BasvuruDurumu.Islemde)
                && dto.HedefDurum == BasvuruDurumu.Atandi)
            {
                if (dto.IslemYapanRol != KullaniciRolu.BirimPersoneli && dto.IslemYapanRol != KullaniciRolu.Yonetici)
                    return IslemSonucu.Hata("Başka birime yönlendirme işlemini yalnızca Birim Personeli veya Yönetici yapabilir.");

                if (dto.HedefBirimId is null || dto.HedefBirimId <= 0)
                    return IslemSonucu.Hata("Yönlendirme için geçerli bir hedef birim seçilmelidir.");

                if (mevcutBirimId.HasValue && dto.HedefBirimId == mevcutBirimId)
                    return IslemSonucu.Hata("Yönlendirme yapılacak hedef birim, mevcut birimden farklı olmalıdır.");

                if (gerekceBos)
                    return IslemSonucu.Hata("Başka birime yönlendirme için gerekçe girilmesi zorunludur.");

                return IslemSonucu.Basari();
            }

            // 3. Atandi -> Islemde (İşleme alma)
            if (mevcutDurum == BasvuruDurumu.Atandi && dto.HedefDurum == BasvuruDurumu.Islemde)
            {
                if (dto.IslemYapanRol != KullaniciRolu.BirimPersoneli)
                    return IslemSonucu.Hata("Başvuruyu işleme alma yetkisi yalnızca Birim Personeline aittir.");

                return IslemSonucu.Basari();
            }

            // 4. Islemde -> Cozuldu (Çözümleme)
            if (mevcutDurum == BasvuruDurumu.Islemde && dto.HedefDurum == BasvuruDurumu.Cozuldu)
            {
                if (dto.IslemYapanRol != KullaniciRolu.BirimPersoneli)
                    return IslemSonucu.Hata("Çözümleme işlemini yalnızca Birim Personeli yapabilir.");

                if (gerekceBos)
                    return IslemSonucu.Hata("Başvuruyu çözüldü olarak işaretlemek için çözüm açıklaması zorunludur.");

                return IslemSonucu.Basari();
            }

            // 5. Reddetme (Yeni -> Reddedildi, Atandi -> Reddedildi veya Islemde -> Reddedildi)
            if (dto.HedefDurum == BasvuruDurumu.Reddedildi)
            {
                if (mevcutDurum == BasvuruDurumu.Yeni && dto.IslemYapanRol != KullaniciRolu.Yonetici)
                    return IslemSonucu.Hata("Henüz atanmamış başvuruyu yalnızca Yönetici reddedebilir.");

                if (dto.IslemYapanRol != KullaniciRolu.BirimPersoneli && dto.IslemYapanRol != KullaniciRolu.Yonetici)
                    return IslemSonucu.Hata("Reddetme işlemini yalnızca Birim Personeli veya Yönetici yapabilir.");

                if (gerekceBos)
                    return IslemSonucu.Hata("Reddetme işlemi için gerekçe girilmesi zorunludur.");

                return IslemSonucu.Basari();
            }

            // 6. Cozuldu -> Kapatildi (Kapatma)
            if (mevcutDurum == BasvuruDurumu.Cozuldu && dto.HedefDurum == BasvuruDurumu.Kapatildi)
            {
                if (dto.IslemYapanRol != KullaniciRolu.Vatandas
                    && dto.IslemYapanRol != KullaniciRolu.Sistem
                    && dto.IslemYapanRol != KullaniciRolu.Yonetici)
                    return IslemSonucu.Hata("Kapatma işlemini yalnızca Vatandaş, Sistem veya Yönetici yapabilir.");

                return IslemSonucu.Basari();
            }

            // 7. Cozuldu -> Islemde (İtiraz / Yeniden Açma)
            if (mevcutDurum == BasvuruDurumu.Cozuldu && dto.HedefDurum == BasvuruDurumu.Islemde)
            {
                if (dto.IslemYapanRol != KullaniciRolu.Vatandas && dto.IslemYapanRol != KullaniciRolu.Yonetici)
                    return IslemSonucu.Hata("İtiraz işlemini yalnızca Vatandaş veya Yönetici yapabilir.");

                if (gerekceBos)
                    return IslemSonucu.Hata("İtiraz işlemi için gerekçe girilmesi zorunludur.");

                return IslemSonucu.Basari();
            }

            return IslemSonucu.Hata("Geçersiz durum geçişi.");
        }
    }
}