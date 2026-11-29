using System;
using System.Collections.Generic;
using System.Linq;
using BelediyeBasvuru.Core.DTOs;
using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Core.Interfaces;

namespace BelediyeBasvuru.Infrastructure.Services
{
    public class MockBasvuruService : IBasvuruService
    {
        private readonly List<BasvuruDetayDto> _basvurular;
        private int _sonId;

        public MockBasvuruService()
        {
            _basvurular = new List<BasvuruDetayDto>
            {
                new BasvuruDetayDto
                {
                    Id = 1,
                    TakipNo = "BLD-2026-0001",
                    TcKimlikNo = "12345678901",
                    AdSoyad = "Örnek Vatandaş",
                    KategoriId = 1,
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
            return _basvurular.ToList();
        }

        public BasvuruDetayDto? BasvuruGetirById(int id)
        {
            return _basvurular.FirstOrDefault(b => b.Id == id);
        }

        public BasvuruDetayDto? BasvuruGetirByTakipNo(string takipNo)
        {
            if (string.IsNullOrWhiteSpace(takipNo))
                return null;

            return _basvurular.FirstOrDefault(
                b => string.Equals(b.TakipNo, takipNo.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public int BasvuruOlustur(BasvuruOlusturDto dto)
        {
            _sonId++;
            var yeniBasvuru = new BasvuruDetayDto
            {
                Id = _sonId,
                TakipNo = $"BLD-2026-{_sonId:D4}",
                TcKimlikNo = dto.TcKimlikNo,
                AdSoyad = dto.AdSoyad,
                KategoriId = dto.KategoriId,
                Konu = dto.Konu,
                Aciklama = dto.Aciklama,
                Durum = BasvuruDurumu.Yeni,
                OlusturmaTarihi = DateTime.UtcNow
            };

            _basvurular.Add(yeniBasvuru);
            return yeniBasvuru.Id;
        }

        public IslemSonucu BasvuruDurumGuncelle(DurumGuncelleDto dto)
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