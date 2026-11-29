using System.Collections.Generic;
using BelediyeBasvuru.Core.DTOs;

namespace BelediyeBasvuru.Core.Interfaces
{
    /// <summary>
    /// Başvurulara eklenen belge/fotoğraf dosyalarının yükleme ve listeleme sınırlarını tanımlar.
    /// </summary>
    public interface IDosyaService
    {
        IslemSonucu DosyaYukle(int basvuruId, string dosyaAdi, byte[] icerik);
        List<string> BasvuruDosyalariniGetir(int basvuruId);
    }
}