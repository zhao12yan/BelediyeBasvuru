using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using BelediyeBasvuru.Core.DTOs;
using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Core.Interfaces;
using BelediyeBasvuru.Infrastructure.Data;
using BelediyeBasvuru.Infrastructure.Kimlik;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BelediyeBasvuru.Tests;

/// <summary>Fotoğrafları diske değil belleğe "kaydeden" test deposu (testler repoya dosya bırakmasın).</summary>
public class BellekDosyaDeposu : IDosyaDepolamaServisi
{
    public ConcurrentDictionary<string, byte[]> Dosyalar { get; } = new();

    public async Task<string> KaydetAsync(Stream dosya, string dosyaAdi, string icerikTuru, long dosyaBoyutu, CancellationToken cancellationToken = default)
    {
        var yol = $"test/{Guid.NewGuid():N}{Path.GetExtension(dosyaAdi)}";
        using var bellek = new MemoryStream();
        await dosya.CopyToAsync(bellek, cancellationToken);
        Dosyalar[yol] = bellek.ToArray();
        return yol;
    }

    public Task<Stream?> AcAsync(string dosyaYolu, CancellationToken cancellationToken = default) =>
        Task.FromResult<Stream?>(Dosyalar.TryGetValue(dosyaYolu, out var bayt) ? new MemoryStream(bayt) : null);

    public Task SilAsync(string dosyaYolu, CancellationToken cancellationToken = default)
    {
        Dosyalar.TryRemove(dosyaYolu, out _);
        return Task.CompletedTask;
    }
}

public class PortalTestUygulamasi : TestUygulamasi
{
    public BellekDosyaDeposu Depo { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(s =>
        {
            s.RemoveAll<IDosyaDepolamaServisi>();
            s.AddSingleton<IDosyaDepolamaServisi>(Depo);
        });
    }
}

/// <summary>
/// K2 portal ekranlarının (Razor + JS) sunucu tarafı: /Basvuru/Olustur, Basarili, Sorgula, Personel, Guncelle.
/// Başvuru servisi Scoped (EF Core) olduğu için servis çağrıları CreateScope() üzerinden yapılır;
/// her test kendi başvurusunu oluşturur.
/// </summary>
public class BasvuruPortaliTestleri(PortalTestUygulamasi factory) : IClassFixture<PortalTestUygulamasi>
{
    private static readonly byte[] PngImzasi = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, 0x49, 0x48, 0x44, 0x52];

    private T Servisle<T>(Func<IBasvuruService, T> islem)
    {
        using var kapsam = factory.Services.CreateScope();
        return islem(kapsam.ServiceProvider.GetRequiredService<IBasvuruService>());
    }

    // Razor Türkçe harfleri kodlar (ş → &#x15F;); metin aramadan önce HTML çözülür.
    private static async Task<string> MetinAsync(HttpResponseMessage yanit) =>
        WebUtility.HtmlDecode(await yanit.Content.ReadAsStringAsync());

    /// <summary>Sunucunun ürettiği alan hataları (asp-validation-for → span.field-validation-error).</summary>
    private static async Task<string> SunucuHatalariAsync(HttpResponseMessage yanit) =>
        string.Join(" | ", Regex.Matches(await yanit.Content.ReadAsStringAsync(), "field-validation-error[^>]*>([^<]*)<")
            .Select(m => WebUtility.HtmlDecode(m.Groups[1].Value)));

    // Açıklamanın sonundaki sayaç her çağrıyı farklı başvuru yapar: aynı metin 2 dakika içinde tekrar
    // gönderilirse çift gönderim koruması (#38) yeni kayıt açmaz.
    private static int _sayac;

    private static Dictionary<string, string> GecerliAlanlar(int kategori = 1, string telefon = "05321234567") => new()
    {
        ["KategoriId"] = kategori.ToString(),
        ["Baslik"] = "Kaldırımda çökme var",
        ["Aciklama"] = $"Okul önündeki kaldırım taşları çökmüş, yayalar için tehlikeli. ({Interlocked.Increment(ref _sayac)})",
        ["MahalleId"] = "102",
        ["AdresTarifi"] = "Okul karşısı",
        ["Telefon"] = telefon,
        ["KvkkOnayi"] = "true"
    };

    private async Task<HttpClient> VatandasAsync()
    {
        var istemci = factory.Istemci();
        await FormYardimcisi.GirisYapAsync(istemci, "vatandas@test.local");
        return istemci;
    }

    private static async Task<HttpResponseMessage> BasvuruGonderAsync(
        HttpClient istemci, Dictionary<string, string> alanlar, params (string ad, byte[] icerik)[] fotograflar)
    {
        var jeton = await FormYardimcisi.JetonAlAsync(istemci, "/Basvuru/Olustur");
        using var icerik = new MultipartFormDataContent { { new StringContent(jeton), "__RequestVerificationToken" } };
        foreach (var (ad, deger) in alanlar) icerik.Add(new StringContent(deger), ad);
        foreach (var (ad, bayt) in fotograflar)
        {
            var dosya = new ByteArrayContent(bayt);
            dosya.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            icerik.Add(dosya, "Fotograflar", ad);
        }
        return await istemci.PostAsync("/Basvuru/Olustur", icerik);
    }

    private BasvuruDetayDto YanittakiBasvuru(HttpResponseMessage yanit)
    {
        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);
        var konum = yanit.Headers.Location!.OriginalString;
        Assert.StartsWith("/Basvuru/Basarili?takipNo=", konum);
        var takipNo = Uri.UnescapeDataString(konum.Split('=')[1]);
        return Assert.IsType<BasvuruDetayDto>(Servisle(s => s.BasvuruGetirByTakipNo(takipNo)));
    }

    private async Task<BasvuruDetayDto> YeniBasvuruAsync(int kategori = 1, string telefon = "05321234567")
    {
        var istemci = await VatandasAsync();
        return YanittakiBasvuru(await BasvuruGonderAsync(istemci, GecerliAlanlar(kategori, telefon)));
    }

    // ===== Başvuru oluşturma =====

    [Fact]
    public async Task Olustur_GirisYapmamis_GiriseYonlendirilir()
    {
        var yanit = await factory.Istemci().GetAsync("/Basvuru/Olustur");

        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);
        Assert.Contains("/Hesap/Giris", yanit.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Olustur_Personel_ErisimEngellenir()
    {
        var istemci = factory.Istemci();
        await FormYardimcisi.GirisYapAsync(istemci, "personel1@test.local");

        var yanit = await istemci.GetAsync("/Basvuru/Olustur");

        Assert.Contains("/Hesap/ErisimEngellendi", yanit.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Olustur_Vatandas_DortAdimliFormuGorur()
    {
        var istemci = await VatandasAsync();

        var html = await istemci.GetStringAsync("/Basvuru/Olustur");

        Assert.Contains("id=\"basvuruForm\"", html);
        Assert.Contains("enctype=\"multipart/form-data\"", html);
        for (var adim = 1; adim <= 4; adim++) Assert.Contains($"id=\"step-content-{adim}\"", html);
        Assert.Contains("/js/portal.js", html);
    }

    [Fact]
    public async Task Olustur_BildirimKaydiBasarisizsa_FotografVeBasvuruGeriAlinir()
    {
        using var istemci = await VatandasAsync();
        using var kapsam = factory.Services.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<AppDbContext>();
        var once = factory.Depo.Dosyalar.Count;
        var sayi = await db.Basvurular.CountAsync();
        await db.Database.ExecuteSqlRawAsync(
            "CREATE TEMP TRIGGER hata BEFORE INSERT ON Bildirimler BEGIN SELECT RAISE(ABORT, 'test'); END;");
        try
        {
            using var yanit = await BasvuruGonderAsync(istemci, GecerliAlanlar(), ("test.png", PngImzasi));
            Assert.Equal(HttpStatusCode.InternalServerError, yanit.StatusCode);
            Assert.Equal(once, factory.Depo.Dosyalar.Count);
            Assert.Equal(sayi, await db.Basvurular.CountAsync());
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("DROP TRIGGER hata;");
        }
    }

    [Fact]
    public async Task Olustur_BirimiOlanKategori_SahibiTelefonuVeFotografiIleKaydedilir_BirimeAtanir()
    {
        var istemci = await VatandasAsync();

        var yanit = await BasvuruGonderAsync(istemci, GecerliAlanlar(kategori: 1), ("cukur.png", PngImzasi));

        var kayit = YanittakiBasvuru(yanit);
        Assert.Equal(BasvuruDurumu.Atandi, kayit.Durum);   // Fen İşleri → Birim 1 (FR-30)
        Assert.Equal(1, kayit.BirimId);
        Assert.Equal("05321234567", kayit.Telefon);
        Assert.False(string.IsNullOrEmpty(kayit.KullaniciId));
        Assert.Equal("vatandas@test.local", kayit.AdSoyad);
        Assert.Equal(37.892, kayit.Enlem);                  // Konum: seçilen mahallenin merkezi
        var foto = Assert.Single(kayit.FotografYollari);
        Assert.True(factory.Depo.Dosyalar.ContainsKey(foto));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(4, 4)]
    [InlineData(5, 5)]
    public async Task Olustur_HerKategoriKendiBirimineOtomatikAtanir(int kategori, int beklenenBirim)
    {
        var kayit = await YeniBasvuruAsync(kategori);

        Assert.Equal(BasvuruDurumu.Atandi, kayit.Durum);    // FR-30 (BaslangicVerisi.Kategoriler)
        Assert.Equal(beklenenBirim, kayit.BirimId);
    }

    // ===== Harita konumu (#22, FR-11) =====

    [Fact]
    public async Task Olustur_HaritaNoktasi_NoktaOlarakKaydedilir()
    {
        var istemci = await VatandasAsync();
        var alanlar = GecerliAlanlar();
        alanlar["Enlem"] = "37.880123";   // "." ondalık; tr-TR kültüründe de doğru okunmalı
        alanlar["Boylam"] = "41.130456";

        var kayit = YanittakiBasvuru(await BasvuruGonderAsync(istemci, alanlar));

        Assert.Equal(37.880123, kayit.Enlem);
        Assert.Equal(41.130456, kayit.Boylam);
    }

    [Theory]
    [InlineData("39.9334", "32.8597")]   // Ankara: Batman sınır kutusu dışında
    [InlineData("37,88", "41,13")]       // virgüllü ondalık kabul edilmez
    [InlineData("37.88", "")]            // yalnız biri dolu
    [InlineData("abc", "41.13")]
    public async Task Olustur_GecersizHaritaNoktasi_Reddedilir(string enlem, string boylam)
    {
        var istemci = await VatandasAsync();
        var once = Servisle(s => s.TumBasvurulariGetir().Count);
        var alanlar = GecerliAlanlar();
        alanlar["Enlem"] = enlem;
        alanlar["Boylam"] = boylam;

        var yanit = await BasvuruGonderAsync(istemci, alanlar);

        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        Assert.Contains("Batman il sınırları içinde", await SunucuHatalariAsync(yanit));
        Assert.Equal(once, Servisle(s => s.TumBasvurulariGetir().Count));
    }

    [Fact]
    public async Task Olustur_HaritaVeMahalleSecenekleriSayfadaVar()
    {
        var istemci = await VatandasAsync();

        var html = await istemci.GetStringAsync("/Basvuru/Olustur");

        Assert.Contains("id=\"konum-haritasi\"", html);
        Assert.Contains("/lib/portal/leaflet.js", html);
        Assert.Contains("integrity=\"sha256-", html);
        Assert.Contains("data-lat=\"37.892\"", html);  // InvariantCulture: "37,892" değil
    }

    [Fact]
    public async Task Olustur_UzantisiPngAmaIcerigiDegil_Reddedilir()
    {
        var istemci = await VatandasAsync();
        var once = Servisle(s => s.TumBasvurulariGetir().Count);

        var yanit = await BasvuruGonderAsync(istemci, GecerliAlanlar(), ("sahte.png", "<script>alert(1)</script>"u8.ToArray()));

        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        Assert.Contains("JPG, PNG veya WebP olmalı", await SunucuHatalariAsync(yanit));
        Assert.Equal(once, Servisle(s => s.TumBasvurulariGetir().Count));
    }

    [Fact]
    public async Task Olustur_UctenFazlaFotograf_Reddedilir()
    {
        var istemci = await VatandasAsync();

        var yanit = await BasvuruGonderAsync(istemci, GecerliAlanlar(),
            ("1.png", PngImzasi), ("2.png", PngImzasi), ("3.png", PngImzasi), ("4.png", PngImzasi));

        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        Assert.Contains("En fazla 3 fotoğraf", await SunucuHatalariAsync(yanit));
    }

    [Theory]
    [InlineData("Telefon", "12345", "05XXXXXXXXX")]
    [InlineData("KvkkOnayi", "false", "KVKK onayını")]
    [InlineData("MahalleId", "999", "Batman içindeki bir mahalle")]
    [InlineData("KategoriId", "", "geçerli bir başvuru kategorisi")]
    public async Task Olustur_GecersizAlan_FormHataylaGeriDoner(string alan, string deger, string beklenenMesaj)
    {
        var istemci = await VatandasAsync();
        var alanlar = GecerliAlanlar();
        alanlar[alan] = deger;

        var yanit = await BasvuruGonderAsync(istemci, alanlar);

        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        Assert.Contains(beklenenMesaj, await SunucuHatalariAsync(yanit));
    }

    [Fact]
    public async Task Basarili_BaskasininTakipNumarasi_404()
    {
        // Gerçek veritabanında örnek kayıt yok: başka bir vatandaşın kaydı oluşturulur;
        // giriş yapmış vatandaş onun ekranını göremez.
        var baskasi = BaskasininBasvurusu();
        var istemci = await VatandasAsync();

        var yanit = await istemci.GetAsync($"/Basvuru/Basarili?takipNo={baskasi.TakipNo}");

        Assert.Equal(HttpStatusCode.NotFound, yanit.StatusCode);
    }

    // ===== Girişsiz sorgu (FR-20…22) =====

    private async Task<string> SorgulaAsync(string takipNo, string son4)
    {
        var yanit = await FormYardimcisi.GonderAsync(factory.Istemci(), "/Basvuru/Sorgula", "/Basvuru/Sorgula",
            new Dictionary<string, string> { ["TakipNo"] = takipNo, ["TelefonSon4"] = son4 });
        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        return await MetinAsync(yanit);
    }

    [Fact]
    public async Task Sorgula_DogruBilgiler_ZamanCizelgesiGorunur_KisiselVeriGorunmez()
    {
        var kayit = await YeniBasvuruAsync(telefon: "05329876543");

        var html = await SorgulaAsync(kayit.TakipNo.ToLowerInvariant(), "6543");

        Assert.Contains($"Takip No: {kayit.TakipNo}", html);
        Assert.Contains("class=\"timeline", html);
        Assert.Contains("Birime Atandı", html);
        Assert.DoesNotContain("vatandas@test.local", html);  // ad
        Assert.DoesNotContain("05329876543", html);          // telefon
        Assert.DoesNotContain("Okul karşısı", html);         // adres
        Assert.DoesNotContain("yayalar için tehlikeli", html); // açıklama
    }

    [Fact]
    public async Task Sorgula_YanlisTelefonVeYokTakipNo_AyniTekTipMesaj()
    {
        var kayit = await YeniBasvuruAsync(telefon: "05321112233");

        var yanlisTelefon = await SorgulaAsync(kayit.TakipNo, "0000");
        var yokKayit = await SorgulaAsync("BLD-2026-999999-9", "2233");

        Assert.Contains("Bilgiler eşleşmedi.", yanlisTelefon);
        Assert.Contains("Bilgiler eşleşmedi.", yokKayit);
        Assert.DoesNotContain("class=\"timeline", yanlisTelefon);
        Assert.DoesNotContain(kayit.TakipNo + "<", yanlisTelefon); // sonuç başlığı yok (girdi kutusundaki değer hariç)
    }

    [Fact]
    public async Task Sorgula_CsrfJetonuOlmadan_400()
    {
        var yanit = await factory.Istemci().PostAsync("/Basvuru/Sorgula", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["TakipNo"] = "BLD-2026-000001-1", ["TelefonSon4"] = "4567" }));

        Assert.Equal(HttpStatusCode.BadRequest, yanit.StatusCode);
    }

    // ===== Personel paneli (H3-K1) =====

    private async Task<HttpClient> PersonelAsync(string eposta = "personel1@test.local")
    {
        var istemci = factory.Istemci();
        await FormYardimcisi.GirisYapAsync(istemci, eposta);
        return istemci;
    }

    private static Task<HttpResponseMessage> GuncelleAsync(HttpClient istemci, int id, BasvuruDurumu hedef,
        string not = "Saha ekibi yönlendirildi.", BasvuruDurumu? gorulen = null)
    {
        var alanlar = new Dictionary<string, string>
        {
            ["BasvuruId"] = id.ToString(),
            ["HedefDurum"] = ((int)hedef).ToString(),
            ["Not"] = not
        };
        if (gorulen.HasValue) alanlar["GorulenDurum"] = gorulen.Value.ToString();
        return FormYardimcisi.GonderAsync(istemci, "/Basvuru/Personel", "/Basvuru/Guncelle", alanlar);
    }

    [Fact]
    public async Task Personel_YalnizKendiBiriminiGorur()
    {
        var kendi = await YeniBasvuruAsync(kategori: 1);
        var kuyrukta = await YeniBasvuruAsync(kategori: 2);
        var istemci = await PersonelAsync();

        var html = await istemci.GetStringAsync("/Basvuru/Personel");

        Assert.Contains(kendi.TakipNo, html);
        Assert.DoesNotContain(kuyrukta.TakipNo, html);
    }

    [Fact]
    public async Task Personel_Vatandas_ErisimEngellenir()
    {
        var istemci = await VatandasAsync();

        var yanit = await istemci.GetAsync("/Basvuru/Personel");

        Assert.Contains("/Hesap/ErisimEngellendi", yanit.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Guncelle_KendiBirimi_IslemdeVeCozulduyeGecer()
    {
        var kayit = await YeniBasvuruAsync(kategori: 1);
        var istemci = await PersonelAsync();

        var islemde = await GuncelleAsync(istemci, kayit.Id, BasvuruDurumu.Islemde);
        var cozuldu = await GuncelleAsync(istemci, kayit.Id, BasvuruDurumu.Cozuldu, "Kaldırım yenilendi.");

        Assert.Equal(HttpStatusCode.Redirect, islemde.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, cozuldu.StatusCode);
        Assert.Equal(BasvuruDurumu.Cozuldu, Servisle(s => s.BasvuruGetirById(kayit.Id))!.Durum);
    }

    [Fact]
    public async Task Guncelle_EskiEkrandanGelenIkinciIslem_ReddedilirVeDenetimeYazilmaz()
    {
        // H3-K4 (#38): iki personel aynı kaydı "Birime Atandı" iken açtı. İlki "İşlemde" yaptı;
        // ikincisinin eski ekrandan gönderdiği "Reddedildi" sessizce üzerine yazılmamalı.
        var kayit = await YeniBasvuruAsync(kategori: 1);
        var birinci = await PersonelAsync();
        var ikinci = await PersonelAsync();

        await GuncelleAsync(birinci, kayit.Id, BasvuruDurumu.Islemde, gorulen: BasvuruDurumu.Atandi);
        var yanit = await GuncelleAsync(ikinci, kayit.Id, BasvuruDurumu.Reddedildi, "Mükerrer başvuru.", gorulen: BasvuruDurumu.Atandi);
        var panel = await MetinAsync(await ikinci.GetAsync("/Basvuru/Personel"));

        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode);
        Assert.Equal(BasvuruDurumu.Islemde, Servisle(s => s.BasvuruGetirById(kayit.Id))!.Durum);
        Assert.Contains("başka biri tarafından güncellendi", panel);
        using var kapsam = factory.Services.CreateScope();
        var gecmis = await kapsam.ServiceProvider.GetRequiredService<IBasvuruDenetimi>().GecmisAsync(kayit.TakipNo);
        Assert.DoesNotContain(gecmis, g => g.Iz.Durum == BasvuruDurumu.Reddedildi);
    }

    [Fact]
    public async Task Olustur_AyniBasvuruIkinciKezGonderilirse_YeniKayitAcilmaz()
    {
        // Çift gönderim (#37/#38): JS kapalıyken ya da geri tuşuyla aynı form yeniden gönderilirse.
        var istemci = await VatandasAsync();
        var alanlar = GecerliAlanlar(kategori: 1);
        var oncekiSayi = Servisle(s => s.TumBasvurulariGetir().Count);

        var ilk = YanittakiBasvuru(await BasvuruGonderAsync(istemci, alanlar));
        var ikinciYanit = await BasvuruGonderAsync(istemci, alanlar);
        var ikinci = YanittakiBasvuru(ikinciYanit);
        var ekran = await MetinAsync(await istemci.GetAsync(ikinciYanit.Headers.Location));

        Assert.Equal(ilk.TakipNo, ikinci.TakipNo);
        Assert.Equal(oncekiSayi + 1, Servisle(s => s.TumBasvurulariGetir().Count));
        Assert.Contains("ikinci kez kaydedilmedi", ekran);
    }

    [Fact]
    public async Task Guncelle_PersonelKapatamaz_DurumDegismez()
    {
        // Çözüldü → Kapatıldı yalnız vatandaş/sistem/yönetici (BasvuruGecisKurallari).
        var kayit = await YeniBasvuruAsync(kategori: 1);
        var istemci = await PersonelAsync();
        await GuncelleAsync(istemci, kayit.Id, BasvuruDurumu.Islemde);
        await GuncelleAsync(istemci, kayit.Id, BasvuruDurumu.Cozuldu, "Kaldırım yenilendi.");

        await GuncelleAsync(istemci, kayit.Id, BasvuruDurumu.Kapatildi);

        Assert.Equal(BasvuruDurumu.Cozuldu, Servisle(s => s.BasvuruGetirById(kayit.Id))!.Durum);
    }

    [Fact]
    public async Task Guncelle_BaskaBiriminKaydi_403()
    {
        var baskaBirim = await YeniBasvuruAsync(kategori: 2); // Park ve Bahçeler → Birim 2
        var istemci = await PersonelAsync();                 // personel1 → Birim 1

        var yanit = await GuncelleAsync(istemci, baskaBirim.Id, BasvuruDurumu.Reddedildi, "Yetki dışı başvuru.");

        Assert.Contains("/Hesap/ErisimEngellendi", yanit.Headers.Location?.OriginalString);
        Assert.Equal(BasvuruDurumu.Atandi, Servisle(s => s.BasvuruGetirById(baskaBirim.Id))!.Durum);
    }

    [Fact]
    public async Task Guncelle_KisaNot_DurumDegismez()
    {
        var kayit = await YeniBasvuruAsync(kategori: 1);
        var istemci = await PersonelAsync();

        await GuncelleAsync(istemci, kayit.Id, BasvuruDurumu.Islemde, "ok");

        Assert.Equal(BasvuruDurumu.Atandi, Servisle(s => s.BasvuruGetirById(kayit.Id))!.Durum);
    }

    [Fact]
    public async Task Guncelle_Yonetici_KuyruktakiniReddedebilir()
    {
        // Birimi olmayan (Yeni) kayıt: portal hep atadığı için doğrudan servisle oluşturulur.
        var kuyrukta = BaskasininBasvurusu();
        var istemci = await PersonelAsync("yonetici@test.local");

        await GuncelleAsync(istemci, kuyrukta.Id, BasvuruDurumu.Reddedildi, "Belediyenin yetki alanı dışında.");

        Assert.Equal(BasvuruDurumu.Reddedildi, Servisle(s => s.BasvuruGetirById(kuyrukta.Id))!.Durum);
    }

    // ===== Fotoğraf (H3-K1 erişim kuralı) =====

    private BasvuruDetayDto BaskasininBasvurusu() => Servisle(s =>
    {
        var id = s.BasvuruOlustur(new BasvuruOlusturDto
        {
            KullaniciId = "baska-vatandas-id",
            AdSoyad = "Başka Vatandaş",
            Telefon = "05551112233",
            KategoriId = 1,
            Baslik = "Başkasının başvurusu",
            Aciklama = "Bu başvuru test vatandaşına ait değildir, görünmemelidir.",
            MahalleId = 101,
            KvkkOnayi = true
        });
        return s.BasvuruGetirById(id)!;
    });

    [Fact]
    public async Task Fotograf_SahibiVeAyniBirimPersoneli_Gorur()
    {
        var vatandas = await VatandasAsync();
        var kayit = YanittakiBasvuru(await BasvuruGonderAsync(vatandas, GecerliAlanlar(kategori: 1), ("foto.png", PngImzasi)));
        var adres = $"/Basvuru/Fotograf/{kayit.TakipNo}?sira=0";

        var sahibi = await vatandas.GetAsync(adres);
        var personel = await (await PersonelAsync()).GetAsync(adres);

        foreach (var yanit in new[] { sahibi, personel })
        {
            Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
            Assert.Equal("image/png", yanit.Content.Headers.ContentType?.MediaType);
            Assert.Equal(PngImzasi, await yanit.Content.ReadAsByteArrayAsync());
            Assert.Contains("no-store", yanit.Headers.CacheControl?.ToString());
        }
    }

    [Fact]
    public async Task Fotograf_BaskaBirimPersoneliVeBaskaVatandas_Goremez()
    {
        var vatandas = await VatandasAsync();
        var kayit = YanittakiBasvuru(await BasvuruGonderAsync(vatandas, GecerliAlanlar(kategori: 2), ("foto.png", PngImzasi)));
        var adres = $"/Basvuru/Fotograf/{kayit.TakipNo}?sira=0";

        var baskaBirim = await (await PersonelAsync()).GetAsync(adres);          // personel1 = Birim 1, kayıt Birim 2
        var birimsiz = await (await PersonelAsync("birimsiz-personel@test.local")).GetAsync(adres);
        var anonim = await factory.Istemci().GetAsync(adres);
        var yokSira = await vatandas.GetAsync($"/Basvuru/Fotograf/{kayit.TakipNo}?sira=5");

        Assert.Equal(HttpStatusCode.NotFound, baskaBirim.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, birimsiz.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, anonim.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, yokSira.StatusCode);
    }

    [Fact]
    public async Task Fotograf_BaskaVatandasinKaydi_Goremez()
    {
        var baskasi = BaskasininBasvurusu();
        var istemci = await VatandasAsync();

        var yanit = await istemci.GetAsync($"/Basvuru/Fotograf/{baskasi.TakipNo}?sira=0");

        Assert.Equal(HttpStatusCode.NotFound, yanit.StatusCode);
    }

    [Fact]
    public async Task Personel_PenceresindeFotografAdresiVar()
    {
        var vatandas = await VatandasAsync();
        var kayit = YanittakiBasvuru(await BasvuruGonderAsync(vatandas, GecerliAlanlar(kategori: 1), ("foto.png", PngImzasi)));
        var istemci = await PersonelAsync();

        var html = await MetinAsync(await istemci.GetAsync("/Basvuru/Personel"));

        Assert.Contains($"/Basvuru/Fotograf/{kayit.TakipNo}?sira=0", html);
        Assert.Contains("Sistem (otomatik)", html);   // durum geçmişi (denetim kaydı) pencere verisinde
    }

    // ===== Denetim izi (H6-K1) =====

    private List<DenetimKaydi> DenetimSatirlari(string takipNo)
    {
        using var kapsam = factory.Services.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<AppDbContext>();
        return db.Set<DenetimKaydi>().AsNoTracking()
            .Where(d => d.Islem == "Basvuru" && d.HedefId == "Basvuru:" + takipNo)
            .OrderBy(d => d.Id)
            .ToList();
    }

    [Fact]
    public async Task Denetim_OlusturmaAtamaVeGuncelleme_VeritabaninaYazilir()
    {
        var kayit = await YeniBasvuruAsync(kategori: 1);
        var istemci = await PersonelAsync();
        await GuncelleAsync(istemci, kayit.Id, BasvuruDurumu.Islemde, "Saha ekibi yönlendirildi.");

        var satirlar = DenetimSatirlari(kayit.TakipNo);

        Assert.Equal(3, satirlar.Count);
        Assert.Equal(kayit.KullaniciId, satirlar[0].YapanId);          // vatandaş oluşturdu
        Assert.Equal("{}", satirlar[0].EskiDeger);
        Assert.Equal("Sistem", satirlar[1].YapanId);                   // otomatik atama
        Assert.Contains("\"BirimId\":1", satirlar[1].YeniDeger);
        Assert.NotEqual(kayit.KullaniciId, satirlar[2].YapanId);       // personel güncelledi
        Assert.Contains("Atandi", satirlar[2].EskiDeger);
        Assert.Contains("Saha ekibi", satirlar[2].YeniDeger);
        Assert.All(satirlar, s => Assert.True(s.ZamanUtc > DateTime.UtcNow.AddMinutes(-5)));
    }

    [Fact]
    public async Task Denetim_ReddedilenGecis_KayitYazilmaz()
    {
        var kayit = await YeniBasvuruAsync(kategori: 1);
        var istemci = await PersonelAsync();

        await GuncelleAsync(istemci, kayit.Id, BasvuruDurumu.Kapatildi); // Atandı → Kapatıldı yasak

        Assert.Equal(2, DenetimSatirlari(kayit.TakipNo).Count);
    }

    [Fact]
    public async Task Sorgula_ZamanCizelgesiTarihGosterir_PersonelNotuGostermez()
    {
        var kayit = await YeniBasvuruAsync(telefon: "05324445566");
        var personel = await PersonelAsync();
        await GuncelleAsync(personel, kayit.Id, BasvuruDurumu.Islemde, "GIZLI-PERSONEL-NOTU ekip gönderildi");

        var html = await SorgulaAsync(kayit.TakipNo, "5566");

        Assert.Contains("İşlemde", html);
        Assert.Matches(@"\d{2}\.\d{2}\.\d{4} \d{2}:\d{2}", html);
        Assert.DoesNotContain("GIZLI-PERSONEL-NOTU", html);
    }

    // ===== Başvurularım / Detay =====

    [Fact]
    public async Task Basvurularim_YalnizKendiBasvurulariniListeler()
    {
        var kendi = await YeniBasvuruAsync();
        var baskasi = BaskasininBasvurusu();
        var istemci = await VatandasAsync();

        var html = await MetinAsync(await istemci.GetAsync("/Basvuru/Basvurularim"));

        Assert.Contains(kendi.TakipNo, html);
        Assert.DoesNotContain(baskasi.TakipNo, html);
    }

    [Fact]
    public async Task Basvurularim_Personel_ErisimEngellenir()
    {
        var istemci = await PersonelAsync();

        var yanit = await istemci.GetAsync("/Basvuru/Basvurularim");

        Assert.Contains("/Hesap/ErisimEngellendi", yanit.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Detay_Sahibi_FotografVeGecmisiGorur()
    {
        var istemci = await VatandasAsync();
        var kayit = YanittakiBasvuru(await BasvuruGonderAsync(istemci, GecerliAlanlar(), ("foto.png", PngImzasi)));

        var html = await MetinAsync(await istemci.GetAsync($"/Basvuru/Detay/{kayit.TakipNo}"));

        Assert.Contains("Durum Geçmişi", html);
        Assert.Contains("Birime Atandı", html);
        Assert.Contains($"/Basvuru/Fotograf/{kayit.TakipNo}?sira=0", html);
    }

    [Fact]
    public async Task Detay_BaskaVatandasinKaydi_404()
    {
        var baskasi = BaskasininBasvurusu();
        var istemci = await VatandasAsync();

        var yanit = await istemci.GetAsync($"/Basvuru/Detay/{baskasi.TakipNo}");

        Assert.Equal(HttpStatusCode.NotFound, yanit.StatusCode);
    }

    [Fact]
    public async Task Detay_GirisYapmamis_GiriseYonlendirilir()
    {
        var kayit = await YeniBasvuruAsync();

        var yanit = await factory.Istemci().GetAsync($"/Basvuru/Detay/{kayit.TakipNo}");

        Assert.Contains("/Hesap/Giris", yanit.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Detay_AyniBirimPersoneli_Gorur_BaskaBirim404()
    {
        var birim1 = await YeniBasvuruAsync(kategori: 1);
        var birim2 = await YeniBasvuruAsync(kategori: 2);
        var personel = await PersonelAsync();   // Birim 1

        Assert.Equal(HttpStatusCode.OK, (await personel.GetAsync($"/Basvuru/Detay/{birim1.TakipNo}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await personel.GetAsync($"/Basvuru/Detay/{birim2.TakipNo}")).StatusCode);
    }

    [Fact]
    public async Task Itiraz_GerekceIster_YenidenAcar_OnayKapatir()
    {
        var b = await YeniBasvuruAsync();
        var p = await PersonelAsync();
        var v = await VatandasAsync();
        await GuncelleAsync(p, b.Id, BasvuruDurumu.Islemde);
        await GuncelleAsync(p, b.Id, BasvuruDurumu.Cozuldu);
        Task<HttpResponseMessage> Karar(string not, bool onay) => FormYardimcisi.GonderAsync(v,
            "/Basvuru/Detay/" + b.TakipNo, "/Basvuru/Karar", new Dictionary<string,string>
            { ["id"] = b.Id.ToString(), ["gerekce"] = not, ["kabul"] = onay.ToString() });
        BasvuruDurumu Durum() => Servisle(x => x.BasvuruGetirById(b.Id))!.Durum;
        await Karar(" ", false);
        Assert.Equal(BasvuruDurumu.Cozuldu, Durum());
        await Karar("Sorun devam ediyor.", false);
        Assert.Equal(BasvuruDurumu.Islemde, Durum());
        await GuncelleAsync(p, b.Id, BasvuruDurumu.Cozuldu);
        await Karar("", true);
        Assert.Equal(BasvuruDurumu.Kapatildi, Durum());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(Infrastructure.Services.IleriIstatistik.Hesapla(db, DateTime.UtcNow).Itiraz > 0);
        Assert.Equal(6, db.Bildirimler.Count(x => x.BasvuruId == b.Id));
    }

    [Fact]
    public async Task Bildirim_BaskasiOkuyamaz_SahibiOkuyabilir()
    {
        var b = await YeniBasvuruAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var id = db.Bildirimler.Single(x => x.BasvuruId == b.Id).Id;
        var p = await PersonelAsync();
        var v = await VatandasAsync();
        Assert.DoesNotContain(b.TakipNo, await p.GetStringAsync("/Bildirim"));
        var alanlar = new Dictionary<string,string> { ["id"] = id.ToString() };
        Assert.Equal(HttpStatusCode.NotFound, (await FormYardimcisi.GonderAsync(p,
            "/Basvuru/Personel", "/Bildirim/Oku", alanlar)).StatusCode);
        await FormYardimcisi.GonderAsync(v, "/Bildirim", "/Bildirim/Oku", alanlar);
        Assert.True(db.Bildirimler.AsNoTracking().Single(x => x.Id == id).Okundu);
    }

    [Fact]
    public async Task Yonlendirme_BirimDegisir_PersonelsizKuyrugaGirer()
    {
        var b = await YeniBasvuruAsync();
        var p = await PersonelAsync();
        await FormYardimcisi.GonderAsync(p, "/Basvuru/Personel", "/Basvuru/Guncelle",
            new Dictionary<string,string> { ["BasvuruId"] = b.Id.ToString(), ["HedefDurum"] = "Atandi",
            ["HedefBirimId"] = "2", ["Not"] = "Park bakımı gerekiyor." });
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var kayit = db.Basvurular.Single(x => x.Id == b.Id);
        Assert.Equal(2, kayit.BirimId);
        Assert.Null(kayit.PersonelId);
        var hesap = db.Users.Single(x => x.Email == "birimsiz-personel@test.local");
        var sonuc = await scope.ServiceProvider.GetRequiredService<HesapYonetimi>().DegistirAsync(
            db.Users.Single(x => x.Email == "yonetici@test.local").Id, hesap.Id, hesap.ConcurrencyStamp!,
            new("BirimPersoneli", 2, false), null);
        Assert.True(sonuc.Succeeded);
        Assert.Equal(hesap.Id, kayit.PersonelId);
        hesap.BirimId = null;
        db.SaveChanges();
        Infrastructure.Services.IsKuyrugu.Dagit(db, 2);
        db.SaveChanges();
    }

    [Fact]
    public async Task Panel_YetkiVeYayinKontrolu()
    {
        var v = await VatandasAsync();
        Assert.False((await v.GetAsync("/Kurum/Panel")).IsSuccessStatusCode);
        var a = await PersonelAsync("yonetici@test.local");
        var alanlar = new Dictionary<string,string> { ["tur"]="Duyuru", ["ad"]="Yayın denemesi",
            ["metin"]="Duyuru metni", ["aktif"]="false" };
        await FormYardimcisi.GonderAsync(a, "/Kurum/Panel", "/Kurum/Kaydet", alanlar);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var id = db.Duyurular.Single().Id;
        Assert.Equal(HttpStatusCode.NotFound, (await v.GetAsync("/Kurum/Duyurular/"+id)).StatusCode);
        alanlar["id"] = id.ToString();
        alanlar["aktif"] = "true";
        await FormYardimcisi.GonderAsync(a, "/Kurum/Panel", "/Kurum/Kaydet", alanlar);
        Assert.Contains("Duyuru metni", await v.GetStringAsync("/Kurum/Duyurular/"+id));
    }

    [Fact]
    public async Task PasifKategori_FormdanVeKayittanCikar()
    {
        var a = await PersonelAsync("yonetici@test.local");
        var alanlar = new Dictionary<string,string> { ["tur"]="Kategori", ["ad"]="Pasif deneme",
            ["birimId"]="1", ["gun"]="7", ["aktif"]="false" };
        await FormYardimcisi.GonderAsync(a, "/Kurum/Panel", "/Kurum/Kaydet", alanlar);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var id = db.Hizmetler.Single(x => x.Ad == "Pasif deneme").Id;
        var v = await VatandasAsync();
        Assert.DoesNotContain("Pasif deneme", await v.GetStringAsync("/Basvuru/Olustur"));
        Assert.Equal(HttpStatusCode.OK, (await BasvuruGonderAsync(v, GecerliAlanlar(id))).StatusCode);
        Assert.False(db.Basvurular.Any(x => x.HizmetId == id));
    }
}
