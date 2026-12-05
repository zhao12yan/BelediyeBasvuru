using System.Collections.Generic;
using BelediyeBasvuru.Core.Enums;
using Xunit;

namespace BelediyeBasvuru.Tests
{
    public class BasvuruAtamaTestleri
    {
        [Fact]
        public void EnUygunPersoneliSec_AktifVeEnAzIsYukuOlanPersoneliSecer()
        {
            var personeller = new List<PersonelIsYuku>
            {
                new(PersonelId: 101, BirimId: 5, AktifMi: true, AktifBasvuruSayisi: 4),
                new(PersonelId: 102, BirimId: 5, AktifMi: true, AktifBasvuruSayisi: 1),
                new(PersonelId: 103, BirimId: 5, AktifMi: false, AktifBasvuruSayisi: 0),
                new(PersonelId: 104, BirimId: 8, AktifMi: true, AktifBasvuruSayisi: 0)
            };

            var secilenId = BasvuruAtamaKurallari.EnUygunPersoneliSec(hedefBirimId: 5, personeller);

            Assert.Equal(102, secilenId);
        }

        [Fact]
        public void EnUygunPersoneliSec_EsitIsYukunde_KucukPersonelIdSecer()
        {
            var personeller = new List<PersonelIsYuku>
            {
                new(PersonelId: 205, BirimId: 3, AktifMi: true, AktifBasvuruSayisi: 2),
                new(PersonelId: 201, BirimId: 3, AktifMi: true, AktifBasvuruSayisi: 2)
            };

            var secilenId = BasvuruAtamaKurallari.EnUygunPersoneliSec(hedefBirimId: 3, personeller);

            Assert.Equal(201, secilenId);
        }

        [Fact]
        public void EnUygunPersoneliSec_BirimdeAktifPersonelYoksa_NullDoner()
        {
            var personeller = new List<PersonelIsYuku>
            {
                new(PersonelId: 301, BirimId: 4, AktifMi: false, AktifBasvuruSayisi: 0)
            };

            var secilenId = BasvuruAtamaKurallari.EnUygunPersoneliSec(hedefBirimId: 4, personeller);

            Assert.Null(secilenId);
        }

        [Fact]
        public void BirimYetkisiDogrula_FarkliBirimPersoneli_HataDoner()
        {
            var sonuc = BasvuruAtamaKurallari.BirimYetkisiDogrula(
                KullaniciRolu.BirimPersoneli,
                kullaniciBirimId: 2,
                basvuruBirimId: 7);

            Assert.False(sonuc.Basarili);
        }

        [Fact]
        public void BirimYetkisiDogrula_AyniBirimPersoneli_BasariliDoner()
        {
            var sonuc = BasvuruAtamaKurallari.BirimYetkisiDogrula(
                KullaniciRolu.BirimPersoneli,
                kullaniciBirimId: 7,
                basvuruBirimId: 7);

            Assert.True(sonuc.Basarili);
        }

        [Fact]
        public void BirimYetkisiDogrula_YoneticiVeSistem_BirimSinirindanMuaf()
        {
            var yoneticiSonuc = BasvuruAtamaKurallari.BirimYetkisiDogrula(KullaniciRolu.Yonetici, null, 7);
            var sistemSonuc = BasvuruAtamaKurallari.BirimYetkisiDogrula(KullaniciRolu.Sistem, null, 7);

            Assert.True(yoneticiSonuc.Basarili);
            Assert.True(sistemSonuc.Basarili);
        }

        [Fact]
        public void BirimYetkisiDogrula_Vatandas_PersonelIslemiYapamaz()
        {
            var sonuc = BasvuruAtamaKurallari.BirimYetkisiDogrula(KullaniciRolu.Vatandas, null, 7);

            Assert.False(sonuc.Basarili);
        }

        [Fact]
        public void IslemNotuDogrula_ZorunluDurumdaKisaNot_HataDoner()
        {
            var sonuc = BasvuruAtamaKurallari.IslemNotuDogrula("ok", zorunluMu: true);

            Assert.False(sonuc.Basarili);
        }

        [Fact]
        public void IslemNotuDogrula_ZorunluDurumdaYeterliNot_BasariliDoner()
        {
            var sonuc = BasvuruAtamaKurallari.IslemNotuDogrula("Vatandaş ile görüşüldü, ekip yönlendirildi.", zorunluMu: true);

            Assert.True(sonuc.Basarili);
        }
    }
}