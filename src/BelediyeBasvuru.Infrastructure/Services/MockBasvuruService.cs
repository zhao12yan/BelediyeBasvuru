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
        private readonly Dictionary<int, string> _basvuruTelefonlari;
        private readonly Dictionary<int, List<BasvuruHareketDto>> _durumGecmisi;
        private int _sonId;

        public MockBasvuruService()
        {
            var ilkTarih = DateTime.UtcNow.AddDays(-1);

            _basvurular = new List<BasvuruDetayDto>
            {
                new BasvuruDetayDto
                {
                    Id = 1,
                    TakipNo = "BLD-2026-000001-1",
                    TcKimlikNo = "12345678901",
                    AdSoyad = "Örnek Vatandaş",
                    KategoriId = 1,
                    MahalleId = 101,
                    AdresTarifi = "Atatürk Bulvarı, Kültür Camii Karşısı",
                    Enlem = 37.887,
                    Boylam = 41.128,
                    BirimId = null,
                    Konu = "Sokak lambası arızası",
                    Aciklama = "Ana cadde üzerindeki lamba yanmıyor.",
                    Durum = BasvuruDurumu.Yeni,
                    OlusturmaTarihi = ilkTarih
                }
            };

            _basvuruTelefonlari = new Dictionary<int, string>
            {
                [1] = "05551234567"
            };

            _durumGecmisi = new Dictionary<int, List<BasvuruHareketDto>>
            {
                [1] = new List<BasvuruHareketDto>
                {
                    new BasvuruHareketDto
                    {
                        EskiDurum = null,
                        YeniDurum = BasvuruDurumu.Yeni,
                        IslemYapanRol = KullaniciRolu.Vatandas,
                        Gerekce = "Başvuru oluşturuldu.",
                        IslemTarihi = ilkTarih
                    }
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
            var simdi = DateTime.UtcNow;

            var yeniBasvuru = new BasvuruDetayDto
            {
                Id = _sonId,
                TakipNo = $"BLD-{simdi.Year}-{_sonId:D6}-{_sonId % 10}",
                TcKimlikNo = dto.TcKimlikNo ?? string.Empty,
                AdSoyad = dto.AdSoyad ?? string.Empty,
                KategoriId = dto.KategoriId,
                MahalleId = dto.MahalleId,
                AdresTarifi = dto.AdresTarifi,
                Enlem = dto.Enlem,
                Boylam = dto.Boylam,
                Konu = dto.Baslik,
                Aciklama = dto.Aciklama,
                Durum = BasvuruDurumu.Yeni,
                OlusturmaTarihi = simdi
            };

            _basvurular.Add(yeniBasvuru);

            if (!string.IsNullOrWhiteSpace(dto.Telefon))
            {
                _basvuruTelefonlari[yeniBasvuru.Id] = dto.Telefon.Trim();
            }

            _durumGecmisi[yeniBasvuru.Id] = new List<BasvuruHareketDto>
            {
                new BasvuruHareketDto
                {
                    EskiDurum = null,
                    YeniDurum = BasvuruDurumu.Yeni,
                    IslemYapanRol = KullaniciRolu.Vatandas,
                    Gerekce = "Başvuru oluşturuldu.",
                    IslemTarihi = simdi
                }
            };

            return yeniBasvuru.Id;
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

            var eskiDurum = basvuru.Durum;
            var simdi = DateTime.UtcNow;

            basvuru.Durum = dto.HedefDurum;
            basvuru.GuncellemeTarihi = simdi;

            if (dto.HedefDurum == BasvuruDurumu.Atandi && dto.HedefBirimId.HasValue)
            {
                basvuru.BirimId = dto.HedefBirimId.Value;
            }

            if (!_durumGecmisi.TryGetValue(basvuru.Id, out var hareketListesi))
            {
                hareketListesi = new List<BasvuruHareketDto>();
                _durumGecmisi[basvuru.Id] = hareketListesi;
            }

            hareketListesi.Add(new BasvuruHareketDto
            {
                EskiDurum = eskiDurum,
                YeniDurum = dto.HedefDurum,
                IslemYapanRol = dto.IslemYapanRol,
                HedefBirimId = dto.HedefBirimId,
                Gerekce = dto.Gerekce,
                IslemTarihi = simdi
            });

            return IslemSonucu.Basari($"Başvuru durumu '{dto.HedefDurum}' olarak güncellendi.");
        }

        // H4-K3 (#39): Takip No + Telefon son 4 hane ile kişisel verisiz güvenli anonim sorgu
        public AnonimTakipSonucuDto? AnonimTakipSorgula(string takipNo, string telefonSon4Hane)
        {
            var (gecerli, temizTakipNo, _) = BasvuruTakipKurallari.TakipNoDogrula(takipNo);
            if (!gecerli)
                return null;

            var basvuru = _basvurular.FirstOrDefault(
                b => string.Equals(b.TakipNo, temizTakipNo, StringComparison.OrdinalIgnoreCase));

            if (basvuru is null)
                return null;

            _basvuruTelefonlari.TryGetValue(basvuru.Id, out var kayitliTelefon);
            if (!BasvuruTakipKurallari.TelefonSon4HaneDogrula(kayitliTelefon, telefonSon4Hane))
                return null;

            _durumGecmisi.TryGetValue(basvuru.Id, out var hareketler);
            return BasvuruTakipKurallari.AnonimSonucaDonustur(basvuru, hareketler);
        }

        // H4-K3 (#39): Vatandaşın kendi başvurularını sayfalı ve filtreli listeleme
        public SayfaliBasvuruSonucuDto KullaniciBasvurulariniGetir(string oturumTcKimlikNo, BasvurularimFiltreDto? filtre = null)
        {
            return BasvuruTakipKurallari.BasvurularimFiltreleVeSayfala(_basvurular, oturumTcKimlikNo, filtre);
        }

        // H4-K3 (#39): Sahiplik kontrollü başvuru detayı ve durum geçmişi
        public VatandasBasvuruDetayDto? VatandasBasvuruDetayGetir(int basvuruId, string oturumTcKimlikNo)
        {
            var basvuru = _basvurular.FirstOrDefault(b => b.Id == basvuruId);
            if (basvuru is null)
                return null;

            if (!BasvuruTakipKurallari.SahiplikDogrula(oturumTcKimlikNo, basvuru.TcKimlikNo))
                return null;

            _durumGecmisi.TryGetValue(basvuru.Id, out var hareketler);

            return new VatandasBasvuruDetayDto
            {
                Basvuru = basvuru,
                DurumGecmisi = hareketler?
                    .OrderBy(h => h.IslemTarihi)
                    .ToList() ?? new List<BasvuruHareketDto>()
            };
        }
    }
}