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
    }
}