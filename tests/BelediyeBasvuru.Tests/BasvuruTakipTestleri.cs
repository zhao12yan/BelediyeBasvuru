using System;
using System.Collections.Generic;
using BelediyeBasvuru.Core.DTOs;
using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Infrastructure.Services;
using Xunit;

namespace BelediyeBasvuru.Tests
{
    public class BasvuruTakipTestleri
    {
        [Fact]
        public void AnonimTakipSorgula_DogruTakipNoVeTelefonSon4Hane_KisiselVerisizOzetDoner()
        {
            var servis = new MockBasvuruService();

            // Örnek kaydın takip no'su: BLD-2026-000001-1, telefonu: 05551234567 (son 4 hane: 4567)
            var sonuc = servis.AnonimTakipSorgula("bld-2026-000001-1", "4567");

            Assert.NotNull(sonuc);
            Assert.Equal("BLD-2026-000001-1", sonuc!.TakipNo);
            Assert.Equal("Sokak lambası arızası", sonuc.Konu);
            Assert.Equal(BasvuruDurumu.Yeni, sonuc.Durum);
            Assert.Single(sonuc.DurumGecmisi);
        }

        [Theory]
        [InlineData("BLD-2026-000001-1", "9999")] // Yanlış telefon son 4 hane
        [InlineData("BLD-2026-000001-1", "45")]   // Eksik hane
        [InlineData("BLD-2026-000001-1", "")]     // Boş telefon
        [InlineData("BLD-2026-999999-9", "4567")] // Olmayan takip no
        [InlineData("GECERSIZ-FORMAT", "4567")]   // Bozuk takip no formatı
        public void AnonimTakipSorgula_YanlisTelefonVeyaTakipNo_NullDoner(string takipNo, string telefonSon4)
        {
            var servis = new MockBasvuruService();

            var sonuc = servis.AnonimTakipSorgula(takipNo, telefonSon4);

            Assert.Null(sonuc);
        }

        [Fact]
        public void KullaniciBasvurulariniGetir_YalnizcaKendiBasvurulariniSayfaliVeFiltreliDoner()
        {
            var servis = new MockBasvuruService();

            // "ahmet-kullanici-id" kullanıcısı için 2 başvuru oluşturalım (sahiplik oturumdaki kullanıcı Id'siyle)
            var id1 = servis.BasvuruOlustur(new BasvuruOlusturDto
            {
                KullaniciId = "ahmet-kullanici-id",
                AdSoyad = "Ahmet Cihan",
                Telefon = "05559876543",
                KategoriId = 1,
                MahalleId = 10,
                Baslik = "Park aydınlatma sorunu",
                Aciklama = "Park içindeki yürüyüş yolu lambaları arızalı.",
                KvkkOnayi = true
            });

            servis.BasvuruOlustur(new BasvuruOlusturDto
            {
                KullaniciId = "ahmet-kullanici-id",
                AdSoyad = "Ahmet Cihan",
                Telefon = "05559876543",
                KategoriId = 2,
                MahalleId = 10,
                Baslik = "Asfalt çukuru onarımı",
                Aciklama = "Okul önündeki yolda derin çukur oluşmuş durumda.",
                KvkkOnayi = true
            });

            // İlk başvuruyu Atandi durumuna çekelim
            servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = id1,
                HedefDurum = BasvuruDurumu.Atandi,
                IslemYapanRol = KullaniciRolu.Yonetici,
                HedefBirimId = 3,
                Gerekce = "Fen İşleri birimine atandı."
            });

            // Filtresiz sorgu: örnek kaydın sahibi başka kullanıcı; yalnız 2 kendi kaydı dönmeli
            var tumKendiKayitlari = servis.KullaniciBasvurulariniGetir("ahmet-kullanici-id");
            Assert.Equal(2, tumKendiKayitlari.ToplamKayit);
            Assert.All(tumKendiKayitlari.Kayitlar, k => Assert.Equal("ahmet-kullanici-id", k.KullaniciId));

            // Durum filtresi: Yalnızca 'Atandi' olan 1 kayıt dönmeli
            var filtreli = servis.KullaniciBasvurulariniGetir("ahmet-kullanici-id", new BasvurularimFiltreDto
            {
                Durum = BasvuruDurumu.Atandi,
                Sayfa = 1,
                SayfaBoyutu = 5
            });
            Assert.Equal(1, filtreli.ToplamKayit);
            Assert.Equal(id1, filtreli.Kayitlar[0].Id);
        }

        [Fact]
        public void VatandasBasvuruDetayGetir_BaskaKullanicininKaydinaErisim_NullDoner()
        {
            var servis = new MockBasvuruService();

            // Id = 1 olan başvuru örnek kullanıcıya ait; başka kullanıcı Id'siyle erişim reddedilmeli (IDOR koruması)
            var yetkisizErisim = servis.VatandasBasvuruDetayGetir(1, "baska-kullanici-id");

            Assert.Null(yetkisizErisim);
        }

        [Fact]
        public void BasvuruDurumGuncelle_PersonelDegisimi_SorgudaVeGecmisteKaliciGorunur()
        {
            var servis = new MockBasvuruService();

            var atamaSonucu = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = 1,
                HedefDurum = BasvuruDurumu.Atandi,
                IslemYapanRol = KullaniciRolu.Yonetici,
                HedefBirimId = 2,
                Gerekce = "Elektrik bakım birimine yönlendirildi."
            });
            Assert.True(atamaSonucu.Basarili);

            var islemSonucu = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = 1,
                HedefDurum = BasvuruDurumu.Islemde,
                IslemYapanRol = KullaniciRolu.BirimPersoneli,
                Gerekce = "Ekip sahaya yönlendirildi."
            });
            Assert.True(islemSonucu.Basarili);

            // Hem anonim sorguda hem vatandaş detayında güncel durum ve 3 adımlı tarihçe görünmeli
            var anonim = servis.AnonimTakipSorgula("BLD-2026-000001-1", "4567");
            var detay = servis.VatandasBasvuruDetayGetir(1, MockBasvuruService.OrnekKullaniciId);

            Assert.NotNull(anonim);
            Assert.Equal(BasvuruDurumu.Islemde, anonim!.Durum);
            Assert.Equal(3, anonim.DurumGecmisi.Count);
            Assert.All(anonim.DurumGecmisi, h => Assert.Null(h.Gerekce)); // FR-22: notlar anonim sorguda yok

            Assert.NotNull(detay);
            Assert.Equal(BasvuruDurumu.Islemde, detay!.Basvuru.Durum);
            Assert.Equal(3, detay.DurumGecmisi.Count);
            Assert.Equal("Ekip sahaya yönlendirildi.", detay.DurumGecmisi[2].Gerekce);
        }
    }
}