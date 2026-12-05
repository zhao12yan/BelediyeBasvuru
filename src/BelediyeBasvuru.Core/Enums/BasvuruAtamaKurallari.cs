using System.Collections.Generic;
using System.Linq;
using BelediyeBasvuru.Core.DTOs;

namespace BelediyeBasvuru.Core.Enums
{
    public record PersonelIsYuku(int PersonelId, int BirimId, bool AktifMi, int AktifBasvuruSayisi);

    public static class BasvuruAtamaKurallari
    {
        public static int? EnUygunPersoneliSec(int hedefBirimId, IEnumerable<PersonelIsYuku>? personeller)
        {
            if (hedefBirimId <= 0 || personeller is null)
                return null;

            var uygunPersonel = personeller
                .Where(p => p.AktifMi && p.BirimId == hedefBirimId && p.PersonelId > 0)
                .OrderBy(p => p.AktifBasvuruSayisi)
                .ThenBy(p => p.PersonelId)
                .FirstOrDefault();

            return uygunPersonel?.PersonelId;
        }

        public static IslemSonucu BirimYetkisiDogrula(
            KullaniciRolu rol,
            int? kullaniciBirimId,
            int? basvuruBirimId)
        {
            // Yönetici ve sistem birim sınırından muaf. Vatandaş personel işlemi yapamaz
            // (kendi kaydına erişimi sahiplik kuralıyla, BasvuruTakipKurallari.SahiplikDogrula).
            if (rol is KullaniciRolu.Yonetici or KullaniciRolu.Sistem)
                return IslemSonucu.Basari("Yetki doğrulandı.");

            if (rol is not KullaniciRolu.BirimPersoneli)
                return IslemSonucu.Hata("Bu işlem yalnız birim personeli veya yönetici tarafından yapılabilir.");

            if (!basvuruBirimId.HasValue || basvuruBirimId.Value <= 0)
                return IslemSonucu.Hata("Başvuru henüz herhangi bir birime atanmamış.");

            if (!kullaniciBirimId.HasValue || kullaniciBirimId.Value != basvuruBirimId.Value)
                return IslemSonucu.Hata("Sadece kendi biriminize atanmış başvurular üzerinde işlem yapabilirsiniz.");

            return IslemSonucu.Basari("Birim yetkisi doğrulandı.");
        }

        public static IslemSonucu IslemNotuDogrula(string? notMetni, bool zorunluMu)
        {
            var temizNot = notMetni?.Trim() ?? string.Empty;

            if (zorunluMu && temizNot.Length < 5)
                return IslemSonucu.Hata("Bu işlem için en az 5 karakterlik açıklama/gerekçe girilmelidir.");

            if (temizNot.Length > 1000)
                return IslemSonucu.Hata("İşlem notu en fazla 1000 karakter olabilir.");

            return IslemSonucu.Basari("İşlem notu geçerli.");
        }
    }
}