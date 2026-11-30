using BelediyeBasvuru.Core.Enums;

namespace BelediyeBasvuru.Core.Interfaces
{
    /// <summary>
    /// Başvuru durumu değiştiğinde vatandaşa veya personele gönderilecek bildirim sınırlarını tanımlar.
    /// </summary>
    public interface IBildirimService
    {
        void DurumDegisikligiBildir(int basvuruId, BasvuruDurumu yeniDurum, string mesaj);
    }
}