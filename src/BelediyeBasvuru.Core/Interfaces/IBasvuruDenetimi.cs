using BelediyeBasvuru.Core.Enums;

namespace BelediyeBasvuru.Core.Interfaces;

/// <summary>
/// H6-K1 (#49) ortak denetim altyapısı — başvuru tarafı.
/// Başvurunun oluşturulması ve her durum değişikliği, hesap yetki değişiklikleriyle AYNI
/// DenetimKayitlari tablosuna yazılır (kim, ne zaman, hangi IP, eski → yeni durum, gerekçe).
/// Bu tablo veritabanındadır: başvuru servisi henüz bellek içi olsa da (#30 bekleniyor) iz kalıcıdır.
/// Durum geçmişi ekranları (personel penceresi, Başvurularım, takip sorgusu) da buradan okur.
/// </summary>
public interface IBasvuruDenetimi
{
    Task KaydetAsync(string takipNo, string yapanId, BasvuruDurumu? eskiDurum, BasvuruDurumIzi yeni,
        string? ip, CancellationToken iptal = default);

    /// <summary>Başvurunun durum geçmişi, eskiden yeniye.</summary>
    Task<IReadOnlyList<BasvuruGecmisSatiri>> GecmisAsync(string takipNo, CancellationToken iptal = default);
}

/// <summary>Denetim satırının "yeni değer" kısmı. YapanRol: Sistem / Vatandas / BirimPersoneli / Yonetici.</summary>
public sealed record BasvuruDurumIzi(BasvuruDurumu Durum, int? BirimId, string? Not, string YapanRol);

public sealed record BasvuruGecmisSatiri(DateTime ZamanUtc, BasvuruDurumIzi Iz);
