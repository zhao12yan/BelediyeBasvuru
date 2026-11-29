using BelediyeBasvuru.Core.DTOs;

namespace BelediyeBasvuru.Core.Interfaces
{
    /// <summary>
    /// Başvuruların ilgili birime/personele otomatik veya manuel atanma sınırlarını tanımlar.
    /// </summary>
    public interface IAtamaService
    {
        IslemSonucu OtomatikAta(int basvuruId, int kategoriId);
        IslemSonucu BirimeYonlendir(int basvuruId, int hedefBirimId, string gerekce);
    }
}