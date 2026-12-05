using System;
using System.Collections.Generic;
using System.Linq;
using BelediyeBasvuru.Core.DTOs;
using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Core.Interfaces;

namespace BelediyeBasvuru.Infrastructure.Services
{
    /// <summary>
    /// Bellek içi (in-memory) başvuru servisi. Veriler uygulama kapanınca silinir.
    /// DependencyInjection.cs'te Singleton olarak kayıtlıdır; gerçek EF Core servisi (H2-K3 #30) gelince
    /// yalnızca oradaki kayıt satırı değişir, ekranlar (BasvuruController) aynı kalır.
    /// </summary>
    public class MockBasvuruService : IBasvuruService
    {
        private readonly List<BasvuruDetayDto> _basvurular;
        private readonly object _kilit = new(); // Singleton: aynı anda gelen isteklerde liste bozulmasın.
        private int _sonId;

        public MockBasvuruService()
        {
            _basvurular = new List<BasvuruDetayDto>
            {
                new BasvuruDetayDto
                {
                    Id = 1,
                    TakipNo = "BLD-2026-000001-1",
                    TcKimlikNo = "12345678901",
                    AdSoyad = "Örnek Vatandaş",
                    Telefon = "05551234567",
                    KategoriId = 1,
                    MahalleId = 101,
                    AdresTarifi = "Atatürk Bulvarı, Kültür Camii Karşısı",
                    Enlem = 37.887,
                    Boylam = 41.128,
                    BirimId = null,
                    Konu = "Sokak lambası arızası",
                    Aciklama = "Ana cadde üzerindeki lamba yanmıyor.",
                    Durum = BasvuruDurumu.Yeni,
                    OlusturmaTarihi = DateTime.UtcNow.AddDays(-1)
                }
            };
            _sonId = 1;
        }

        public List<BasvuruDetayDto> TumBasvurulariGetir()
        {
            lock (_kilit)
            {
                return _basvurular.ToList();
            }
        }

        public BasvuruDetayDto? BasvuruGetirById(int id)
        {
            lock (_kilit)
            {
                return _basvurular.FirstOrDefault(b => b.Id == id);
            }
        }

        public BasvuruDetayDto? BasvuruGetirByTakipNo(string takipNo)
        {
            if (string.IsNullOrWhiteSpace(takipNo))
                return null;

            lock (_kilit)
            {
                return _basvurular.FirstOrDefault(
                    b => string.Equals(b.TakipNo, takipNo.Trim(), StringComparison.OrdinalIgnoreCase));
            }
        }

        public int BasvuruOlustur(BasvuruOlusturDto dto)
        {
            lock (_kilit)
            {
                _sonId++;
                var yeniBasvuru = new BasvuruDetayDto
                {
                    Id = _sonId,
                    TakipNo = $"BLD-{DateTime.UtcNow.Year}-{_sonId:D6}-{_sonId % 10}",
                    TcKimlikNo = dto.TcKimlikNo ?? string.Empty,
                    AdSoyad = dto.AdSoyad ?? string.Empty,
                    Telefon = dto.Telefon,
                    KullaniciId = dto.KullaniciId,
                    KategoriId = dto.KategoriId,
                    MahalleId = dto.MahalleId,
                    AdresTarifi = dto.AdresTarifi,
                    Enlem = dto.Enlem,
                    Boylam = dto.Boylam,
                    Konu = dto.Baslik,
                    Aciklama = dto.Aciklama,
                    FotografYollari = dto.FotografYollari.ToList(),
                    Durum = BasvuruDurumu.Yeni,
                    OlusturmaTarihi = DateTime.UtcNow
                };

                _basvurular.Add(yeniBasvuru);
                return yeniBasvuru.Id;
            }
        }

        /// <summary>
        /// Eski imza; K5 testleri (#63) bu çağrıyı kullanıyor. DTO'lu sürüme yönlendirir.
        /// </summary>
        public int BasvuruOlustur(string tcKimlikNo, string adSoyad, string konu, string detay)
            => BasvuruOlustur(new BasvuruOlusturDto
            {
                TcKimlikNo = tcKimlikNo,
                AdSoyad = adSoyad,
                Baslik = konu,
                Aciklama = detay
            });

        public IslemSonucu BasvuruDurumGuncelle(DurumGuncelleDto dto)
        {
            lock (_kilit)
            {
                var basvuru = _basvurular.FirstOrDefault(b => b.Id == dto.BasvuruId);
                if (basvuru is null)
                {
                    return IslemSonucu.Hata($"Id={dto.BasvuruId} olan başvuru bulunamadı.");
                }

                var dogrulama = BasvuruGecisKurallari.GecisiDogrula(basvuru.Durum, basvuru.BirimId, dto);
                if (!dogrulama.Basarili)
                {
                    return dogrulama;
                }

                basvuru.Durum = dto.HedefDurum;
                basvuru.GuncellemeTarihi = DateTime.UtcNow;

                if (dto.HedefDurum == BasvuruDurumu.Atandi && dto.HedefBirimId.HasValue)
                {
                    basvuru.BirimId = dto.HedefBirimId.Value;
                }

                return IslemSonucu.Basari($"Başvuru durumu '{dto.HedefDurum}' olarak güncellendi.");
            }
        }
    }
}
