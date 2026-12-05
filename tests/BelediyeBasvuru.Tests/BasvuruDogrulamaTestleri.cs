using BelediyeBasvuru.Core.DTOs;
using BelediyeBasvuru.Core.Enums;
using Xunit;

namespace BelediyeBasvuru.Tests
{
    public class BasvuruDogrulamaTestleri
    {
        private static BasvuruOlusturDto GecerliDtoOlustur() => new()
        {
            TcKimlikNo = "10000000146",
            AdSoyad = "Ahmet Yılmaz",
            Telefon = "0555 123 45 67",
            KategoriId = 1,
            MahalleId = 10,
            Baslik = "Sokak lambası arızası",
            Aciklama = "Ana cadde üzerindeki 3 numaralı direğin lambası iki gündür yanmıyor.",
            Enlem = 37.887,
            Boylam = 41.128,
            KvkkOnayi = true
        };

        [Fact]
        public void OlusturmaDtoDogrula_TumAlanlarGecerliyse_BasariliDoner()
        {
            var dto = GecerliDtoOlustur();

            var sonuc = BasvuruDogrulamaKurallari.OlusturmaDtoDogrula(dto);

            Assert.True(sonuc.Basarili);
        }

        [Theory]
        [InlineData(0, 1)]
        [InlineData(-5, 1)]
        [InlineData(1, 0)]
        [InlineData(1, -2)]
        public void OlusturmaDtoDogrula_KategoriVeyaMahalleGecersizse_HataDoner(int kategoriId, int mahalleId)
        {
            var dto = GecerliDtoOlustur();
            dto.KategoriId = kategoriId;
            dto.MahalleId = mahalleId;

            var sonuc = BasvuruDogrulamaKurallari.OlusturmaDtoDogrula(dto);

            Assert.False(sonuc.Basarili);
        }

        [Theory]
        [InlineData("")]
        [InlineData("Kısa")]
        public void OlusturmaDtoDogrula_BaslikCokKisaysa_HataDoner(string baslik)
        {
            var dto = GecerliDtoOlustur();
            dto.Baslik = baslik;

            var sonuc = BasvuruDogrulamaKurallari.OlusturmaDtoDogrula(dto);

            Assert.False(sonuc.Basarili);
        }

        [Fact]
        public void OlusturmaDtoDogrula_Aciklama20KarakterdenKisaysa_HataDoner()
        {
            var dto = GecerliDtoOlustur();
            dto.Aciklama = "Çok kısa açıklama.";

            var sonuc = BasvuruDogrulamaKurallari.OlusturmaDtoDogrula(dto);

            Assert.False(sonuc.Basarili);
        }

        [Theory]
        [InlineData("12345")]
        [InlineData("01234567890")]
        [InlineData("09991234567")]
        public void OlusturmaDtoDogrula_TelefonGecersizse_HataDoner(string hataliTelefon)
        {
            var dto = GecerliDtoOlustur();
            dto.Telefon = hataliTelefon;

            var sonuc = BasvuruDogrulamaKurallari.OlusturmaDtoDogrula(dto);

            Assert.False(sonuc.Basarili);
        }

        [Theory]
        [InlineData("12345678901")]
        [InlineData("00000000000")]
        [InlineData("12345")]
        public void OlusturmaDtoDogrula_TcKimlikNoGecersizse_HataDoner(string hataliTc)
        {
            var dto = GecerliDtoOlustur();
            dto.TcKimlikNo = hataliTc;

            var sonuc = BasvuruDogrulamaKurallari.OlusturmaDtoDogrula(dto);

            Assert.False(sonuc.Basarili);
        }

        [Fact]
        public void OlusturmaDtoDogrula_SadeceEnlemVeyaBoylamVerilmisse_HataDoner()
        {
            var dto = GecerliDtoOlustur();
            dto.Boylam = null;

            var sonuc = BasvuruDogrulamaKurallari.OlusturmaDtoDogrula(dto);

            Assert.False(sonuc.Basarili);
        }

        [Fact]
        public void OlusturmaDtoDogrula_KoordinatTurkiyeDisindaysa_HataDoner()
        {
            var dto = GecerliDtoOlustur();
            dto.Enlem = 51.5074; // Londra
            dto.Boylam = -0.1278;

            var sonuc = BasvuruDogrulamaKurallari.OlusturmaDtoDogrula(dto);

            Assert.False(sonuc.Basarili);
        }

        [Fact]
        public void OlusturmaDtoDogrula_KvkkOnayiVerilmemisse_HataDoner()
        {
            var dto = GecerliDtoOlustur();
            dto.KvkkOnayi = false;

            var sonuc = BasvuruDogrulamaKurallari.OlusturmaDtoDogrula(dto);

            Assert.False(sonuc.Basarili);
        }

        [Theory]
        [InlineData(BasvuruDogrulamaKurallari.EnUzunAdres, true)]
        [InlineData(BasvuruDogrulamaKurallari.EnUzunAdres + 1, false)]
        public void OlusturmaDtoDogrula_AdresUzunlugu_SinirdaKabulUstundeRet(int uzunluk, bool beklenen)
        {
            var dto = GecerliDtoOlustur();
            dto.AdresTarifi = new string('x', uzunluk);

            var sonuc = BasvuruDogrulamaKurallari.OlusturmaDtoDogrula(dto);

            Assert.Equal(beklenen, sonuc.Basarili);
        }
    }
}