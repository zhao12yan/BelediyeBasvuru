using BelediyeBasvuru.Core.DTOs;
using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Infrastructure.Services;
using Xunit;

namespace BelediyeBasvuru.Tests
{
    public class BasvuruGecisVeServisTestleri
    {
        [Theory]
        [InlineData(BasvuruDurumu.Yeni, BasvuruDurumu.Atandi)]
        [InlineData(BasvuruDurumu.Atandi, BasvuruDurumu.Islemde)]
        [InlineData(BasvuruDurumu.Atandi, BasvuruDurumu.Atandi)]
        [InlineData(BasvuruDurumu.Atandi, BasvuruDurumu.Reddedildi)]
        [InlineData(BasvuruDurumu.Islemde, BasvuruDurumu.Cozuldu)]
        [InlineData(BasvuruDurumu.Islemde, BasvuruDurumu.Atandi)]
        [InlineData(BasvuruDurumu.Islemde, BasvuruDurumu.Reddedildi)]
        [InlineData(BasvuruDurumu.Cozuldu, BasvuruDurumu.Kapatildi)]
        [InlineData(BasvuruDurumu.Cozuldu, BasvuruDurumu.Islemde)]
        public void GecisIzinliMi_IzinliGecisler_TrueDonmeli(BasvuruDurumu mevcut, BasvuruDurumu hedef)
        {
            Assert.True(BasvuruGecisKurallari.GecisIzinliMi(mevcut, hedef));
        }

        [Theory]
        [InlineData(BasvuruDurumu.Yeni, BasvuruDurumu.Islemde)]
        [InlineData(BasvuruDurumu.Yeni, BasvuruDurumu.Cozuldu)]
        [InlineData(BasvuruDurumu.Yeni, BasvuruDurumu.Kapatildi)]
        [InlineData(BasvuruDurumu.Kapatildi, BasvuruDurumu.Islemde)]
        [InlineData(BasvuruDurumu.Reddedildi, BasvuruDurumu.Atandi)]
        [InlineData(BasvuruDurumu.Cozuldu, BasvuruDurumu.Atandi)]
        public void GecisIzinliMi_YasakGecisler_FalseDonmeli(BasvuruDurumu mevcut, BasvuruDurumu hedef)
        {
            Assert.False(BasvuruGecisKurallari.GecisIzinliMi(mevcut, hedef));
        }

        [Fact]
        public void BasvuruDurumGuncelle_OlmayanKayit_BasarisizDonmeli()
        {
            var servis = new MockBasvuruService();

            var sonuc = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = 9999,
                HedefDurum = BasvuruDurumu.Atandi,
                IslemYapanRol = KullaniciRolu.Yonetici,
                HedefBirimId = 2
            });

            Assert.False(sonuc.Basarili);
        }

        [Fact]
        public void BasvuruDurumGuncelle_YasakGecis_KaydiDegistirmemeli()
        {
            var servis = new MockBasvuruService();

            // Id=1 başlangıçta 'Yeni' durumundadır; doğrudan 'Cozuldu' yapılamaz.
            var sonuc = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = 1,
                HedefDurum = BasvuruDurumu.Cozuldu,
                IslemYapanRol = KullaniciRolu.BirimPersoneli,
                Gerekce = "Doğrudan çözüm denemesi"
            });

            var kayit = servis.BasvuruGetirById(1);

            Assert.False(sonuc.Basarili);
            Assert.NotNull(kayit);
            Assert.Equal(BasvuruDurumu.Yeni, kayit!.Durum);
        }

        [Fact]
        public void BasvuruDurumGuncelle_Yonlendirme_RolBirimVeGerekceKontroluYapmali()
        {
            var servis = new MockBasvuruService();

            // Önce Yeni -> Atandi (Birim 10)
            var atamaSonucu = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = 1,
                HedefDurum = BasvuruDurumu.Atandi,
                IslemYapanRol = KullaniciRolu.Yonetici,
                HedefBirimId = 10
            });
            Assert.True(atamaSonucu.Basarili);

            // 1) Vatandaş yönlendirme yapamaz
            var vatandasDenemesi = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = 1,
                HedefDurum = BasvuruDurumu.Atandi,
                IslemYapanRol = KullaniciRolu.Vatandas,
                HedefBirimId = 20,
                Gerekce = "Yanlış birim"
            });
            Assert.False(vatandasDenemesi.Basarili);

            // 2) Aynı birime yönlendirme yapılamaz
            var ayniBirimDenemesi = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = 1,
                HedefDurum = BasvuruDurumu.Atandi,
                IslemYapanRol = KullaniciRolu.BirimPersoneli,
                HedefBirimId = 10,
                Gerekce = "Aynı birim"
            });
            Assert.False(ayniBirimDenemesi.Basarili);

            // 3) Gerekçesiz yönlendirme yapılamaz
            var gerekcesizDeneme = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = 1,
                HedefDurum = BasvuruDurumu.Atandi,
                IslemYapanRol = KullaniciRolu.BirimPersoneli,
                HedefBirimId = 20,
                Gerekce = ""
            });
            Assert.False(gerekcesizDeneme.Basarili);

            // 4) Geçerli yönlendirme (Farklı birim + yetkili rol + gerekçe)
            var gecerliYonlendirme = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = 1,
                HedefDurum = BasvuruDurumu.Atandi,
                IslemYapanRol = KullaniciRolu.BirimPersoneli,
                HedefBirimId = 20,
                Gerekce = "Fen İşleri biriminin görev alanına giriyor."
            });

            var kayit = servis.BasvuruGetirById(1);
            Assert.True(gecerliYonlendirme.Basarili);
            Assert.Equal(20, kayit!.BirimId);
            Assert.Equal(BasvuruDurumu.Atandi, kayit.Durum);
        }

        [Fact]
        public void BasvuruDurumGuncelle_Itiraz_SadeceYetkiliRolVeGerekceIleCalismali()
        {
            var servis = new MockBasvuruService();

            // Yeni -> Atandi -> Islemde -> Cozuldu akışı
            servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = 1,
                HedefDurum = BasvuruDurumu.Atandi,
                IslemYapanRol = KullaniciRolu.Sistem,
                HedefBirimId = 5
            });
            servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = 1,
                HedefDurum = BasvuruDurumu.Islemde,
                IslemYapanRol = KullaniciRolu.BirimPersoneli
            });
            servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = 1,
                HedefDurum = BasvuruDurumu.Cozuldu,
                IslemYapanRol = KullaniciRolu.BirimPersoneli,
                Gerekce = "Lamba değiştirildi."
            });

            // 1) Birim personeli itiraz edemez
            var personelItiraz = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = 1,
                HedefDurum = BasvuruDurumu.Islemde,
                IslemYapanRol = KullaniciRolu.BirimPersoneli,
                Gerekce = "Tekrar açıyorum"
            });
            Assert.False(personelItiraz.Basarili);

            // 2) Vatandaş gerekçesiz itiraz edemez
            var gerekcesizItiraz = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = 1,
                HedefDurum = BasvuruDurumu.Islemde,
                IslemYapanRol = KullaniciRolu.Vatandas,
                Gerekce = "   "
            });
            Assert.False(gerekcesizItiraz.Basarili);

            // 3) Vatandaş gerekçe ile itiraz ettiğinde durum 'Islemde' olmalı
            var gecerliItiraz = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = 1,
                HedefDurum = BasvuruDurumu.Islemde,
                IslemYapanRol = KullaniciRolu.Vatandas,
                Gerekce = "Lamba hâlâ yanmıyor."
            });

            var kayit = servis.BasvuruGetirById(1);
            Assert.True(gecerliItiraz.Basarili);
            Assert.Equal(BasvuruDurumu.Islemde, kayit!.Durum);
        }
    }
}