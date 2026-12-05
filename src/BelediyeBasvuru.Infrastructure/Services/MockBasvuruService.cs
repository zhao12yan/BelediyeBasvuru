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
    /// Uygulama gerçek EF Core servisini (BasvuruService, H2-K3 #30) kullanır; bu sınıf yalnız
    /// birim testlerinde veritabanısız örnek servis olarak durur.
    /// </summary>
    public class MockBasvuruService : IBasvuruService
    {
        /// <summary>Örnek kaydın sahibi (H4-K3 sahiplik testleri).</summary>
        public const string OrnekKullaniciId = "ornek-vatandas-id";

        private readonly List<BasvuruDetayDto> _basvurular;
        // H4-K3: her başvurunun durum geçmişi (gerçek serviste DenetimKayitlari tablosu).
        private readonly Dictionary<int, List<BasvuruHareketDto>> _durumGecmisi;
        private readonly object _kilit = new(); // Aynı anda gelen çağrılarda liste bozulmasın.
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
                    Telefon = "05551234567",
                    KullaniciId = OrnekKullaniciId,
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

            _durumGecmisi = new Dictionary<int, List<BasvuruHareketDto>>
            {
                [1] = new List<BasvuruHareketDto> { OlusturmaHareketi(ilkTarih) }
            };

            _sonId = 1;
        }

        private static BasvuruHareketDto OlusturmaHareketi(DateTime tarih) => new()
        {
            EskiDurum = null,
            YeniDurum = BasvuruDurumu.Yeni,
            IslemYapanRol = KullaniciRolu.Vatandas,
            Gerekce = "Başvuru oluşturuldu.",
            IslemTarihi = tarih
        };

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
                var simdi = DateTime.UtcNow;
                var yeniBasvuru = new BasvuruDetayDto
                {
                    Id = _sonId,
                    TakipNo = $"BLD-{simdi.Year}-{_sonId:D6}-{_sonId % 10}",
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
                    OlusturmaTarihi = simdi
                };

                _basvurular.Add(yeniBasvuru);
                _durumGecmisi[yeniBasvuru.Id] = new List<BasvuruHareketDto> { OlusturmaHareketi(simdi) };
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

                // H3-K4 (#38): eski ekrana bakarak yapılan güncelleme reddedilir (gerçek servisle aynı kural).
                if (dto.BeklenenDurum.HasValue && dto.BeklenenDurum.Value != basvuru.Durum)
                {
                    return IslemSonucu.Hata(BasvuruService.EszamanliGuncellemeMesaji);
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

                // H3-K3: her başarılı durum değişiminde kim/ne zaman/eski-yeni durum kaydı.
                if (!_durumGecmisi.TryGetValue(basvuru.Id, out var hareketler))
                {
                    hareketler = new List<BasvuruHareketDto>();
                    _durumGecmisi[basvuru.Id] = hareketler;
                }

                hareketler.Add(new BasvuruHareketDto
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
        }

        // H4-K3 (#39): Takip No + Telefon son 4 hane ile kişisel verisiz güvenli anonim sorgu
        public AnonimTakipSonucuDto? AnonimTakipSorgula(string takipNo, string telefonSon4Hane)
        {
            var (gecerli, temizTakipNo, _) = BasvuruTakipKurallari.TakipNoDogrula(takipNo);
            if (!gecerli)
                return null;

            lock (_kilit)
            {
                var basvuru = _basvurular.FirstOrDefault(
                    b => string.Equals(b.TakipNo, temizTakipNo, StringComparison.OrdinalIgnoreCase));

                if (basvuru is null || !BasvuruTakipKurallari.TelefonSon4HaneDogrula(basvuru.Telefon, telefonSon4Hane))
                    return null;

                _durumGecmisi.TryGetValue(basvuru.Id, out var hareketler);
                return BasvuruTakipKurallari.AnonimSonucaDonustur(basvuru, hareketler);
            }
        }

        // H4-K3 (#39): Vatandaşın kendi başvurularını sayfalı ve filtreli listeleme
        public SayfaliBasvuruSonucuDto KullaniciBasvurulariniGetir(string kullaniciId, BasvurularimFiltreDto? filtre = null)
        {
            lock (_kilit)
            {
                return BasvuruTakipKurallari.BasvurularimFiltreleVeSayfala(_basvurular.ToList(), kullaniciId, filtre);
            }
        }

        // Çift gönderim koruması (gerçek servisle aynı kural).
        public BasvuruDetayDto? YakinZamandaAyniBasvuru(string kullaniciId, string baslik, string aciklama, TimeSpan pencere)
        {
            if (string.IsNullOrWhiteSpace(kullaniciId))
                return null;

            var sinir = DateTime.UtcNow - pencere;
            lock (_kilit)
            {
                return _basvurular
                    .Where(b => b.KullaniciId == kullaniciId && b.OlusturmaTarihi >= sinir
                        && b.Konu == (baslik ?? string.Empty).Trim() && b.Aciklama == (aciklama ?? string.Empty).Trim())
                    .OrderByDescending(b => b.Id)
                    .FirstOrDefault();
            }
        }

        // H4-K3 (#39): Sahiplik kontrollü başvuru detayı ve durum geçmişi
        public VatandasBasvuruDetayDto? VatandasBasvuruDetayGetir(int basvuruId, string kullaniciId)
        {
            lock (_kilit)
            {
                var basvuru = _basvurular.FirstOrDefault(b => b.Id == basvuruId);
                if (basvuru is null || !BasvuruTakipKurallari.SahiplikDogrula(kullaniciId, basvuru.KullaniciId))
                    return null;

                _durumGecmisi.TryGetValue(basvuru.Id, out var hareketler);
                return new VatandasBasvuruDetayDto
                {
                    Basvuru = basvuru,
                    DurumGecmisi = hareketler?.OrderBy(h => h.IslemTarihi).ToList() ?? new List<BasvuruHareketDto>()
                };
            }
        }
    }
}
