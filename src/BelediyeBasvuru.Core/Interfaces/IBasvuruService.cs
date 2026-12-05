using System.Collections.Generic;
using BelediyeBasvuru.Core.DTOs;

namespace BelediyeBasvuru.Core.Interfaces
{
    public interface IBasvuruService
    {
        List<BasvuruDetayDto> TumBasvurulariGetir();
        BasvuruDetayDto? BasvuruGetirById(int id);
        BasvuruDetayDto? BasvuruGetirByTakipNo(string takipNo);
        int BasvuruOlustur(BasvuruOlusturDto dto);
        IslemSonucu BasvuruDurumGuncelle(DurumGuncelleDto dto);

        // H4-K3 (#39): Güvenli anonim takip, Başvurularım ve sahiplik kontrollü detay/geçmiş.
        // kullaniciId: oturumdaki Identity kullanıcısının Id'si (formdan değil oturumdan alınır).
        AnonimTakipSonucuDto? AnonimTakipSorgula(string takipNo, string telefonSon4Hane);
        SayfaliBasvuruSonucuDto KullaniciBasvurulariniGetir(string kullaniciId, BasvurularimFiltreDto? filtre = null);
        VatandasBasvuruDetayDto? VatandasBasvuruDetayGetir(int basvuruId, string kullaniciId);

        // Çift gönderim koruması: aynı vatandaşın pencere içindeki aynı başlık + açıklamalı kaydı (yoksa null).
        BasvuruDetayDto? YakinZamandaAyniBasvuru(string kullaniciId, string baslik, string aciklama, System.TimeSpan pencere);
    }
}