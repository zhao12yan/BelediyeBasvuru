using System.Net;
using System.Security.Claims;
using BelediyeBasvuru.Core.Yetki;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace BelediyeBasvuru.Tests;

/// <summary>Testlerde kullanılan sahte kayıt (gerçekte Basvuru bu arayüzü uygular).</summary>
// RECORD: IYetkiliKayit arayüzünü uygulayan sahte başvuru kaydı (sadece test için).
public sealed record OrnekKayit(int No, string? SahipKullaniciId, int? BirimId) : IYetkiliKayit;

/// <summary>Testler için kimlik üretir (giriş yapmış kullanıcı gibi).</summary>
// STATIC SINIF (internal = sadece bu test projesinde): Her testte giriş formu doldurmadan hazır kullanıcı kimliği üretir.
internal static class Kimlikler
{
    // METOT (fonksiyon): Verilen id, rol ve opsiyonel birimId ile ASP.NET Core'daki User nesnesi (ClaimsPrincipal) üretir.
    public static ClaimsPrincipal Olustur(string id, string rol, int? birimId = null)
    {
        // Claim = kimlik kartındaki her bir bilgi etiketi (ID ve Rol).
        var claimler = new List<Claim> { new(ClaimTypes.NameIdentifier, id), new(ClaimTypes.Role, rol) };
        if (birimId is not null)
        {
            // Birim personeli ise hangi birime ait olduğu bilgisini de kimlik kartına ekler.
            claimler.Add(new Claim(OzelClaimler.BirimId, birimId.Value.ToString()));
        }

        // "Test" kimlik türü verildiği için sistem bu kullanıcıyı giriş yapmış (IsAuthenticated = true) sayar.
        return new ClaimsPrincipal(new ClaimsIdentity(claimler, "Test"));
    }

    // 5 HAZIR TEST KULLANICISI (public static readonly alanlar):
    public static readonly ClaimsPrincipal Girissiz = new(new ClaimsIdentity());                  // Giriş yapmamış ziyaretçi
    public static readonly ClaimsPrincipal Yonetici = Olustur("y1", Roller.Yonetici);             // Yönetici (her şeye erişir)
    public static readonly ClaimsPrincipal Personel1 = Olustur("p1", Roller.BirimPersoneli, 1);   // 1. birimin personeli
    public static readonly ClaimsPrincipal BirimsizPersonel = Olustur("p0", Roller.BirimPersoneli); // Birimi olmayan personel (erişemez)
    public static readonly ClaimsPrincipal VatandasA = Olustur("vA", Roller.Vatandas);            // Vatandaş A (sadece kendi kaydı)
}

/// <summary>
/// H3-K1: Kayıt düzeyinde erişim kuralları (sahiplik / aynı birim / yönetici).
/// "Başka kullanıcının/birimin kaydına doğrudan istek reddediliyor" koşulunun kural tarafı.
/// </summary>
public class ErisimKurallariTestleri
{
    // Test için 3 örnek başvuru kaydı (No, SahipKullaniciId, BirimId):
    private static readonly OrnekKayit AKaydiBirim1 = new(1, "vA", 1);      // 1 nolu kayıt: Vatandaş A'nın, Birim 1'de
    private static readonly OrnekKayit BKaydiBirim2 = new(2, "vB", 2);      // 2 nolu kayıt: Vatandaş B'nin, Birim 2'de
    private static readonly OrnekKayit AtanmamisBKaydi = new(3, "vB", null); // 3 nolu kayıt: Vatandaş B'nin, henüz birime atanmamış
    private static readonly OrnekKayit[] Tumu = [AKaydiBirim1, BKaydiBirim2, AtanmamisBKaydi]; // 3 kaydın tamamını tutan dizi

    // YETKİ MATRİSİ (TheoryData): Hangi kullanıcı, hangi kayda erişebilir (true) veya erişemez (false)?
    public static TheoryData<string, int, bool> Matris => new()
    {
        // kullanıcı,          kayıt no, erişebilir mi?
        { "yonetici",           1, true },  { "yonetici", 2, true },  { "yonetici", 3, true },    // Yönetici her kayda erişir
        { "personel1",          1, true },  { "personel1", 2, false }, { "personel1", 3, false }, // Personel1 sadece Birim 1'e erişir
        { "birimsizPersonel",   1, false }, { "birimsizPersonel", 2, false },                     // Birimsiz personel hiçbirine erişemez
        { "vatandasA",          1, true },  { "vatandasA", 2, false }, { "vatandasA", 3, false }, // Vatandaş A sadece kendi kaydına erişir
        { "girissiz",           1, false },                                                       // Girişsiz kimse erişemez
    };

    // Yardımcı switch ifadesi: String kullanıcı adını yukarıdaki hazır ClaimsPrincipal nesnesine eşler.
    private static ClaimsPrincipal Kullanici(string ad) => ad switch
    {
        "yonetici" => Kimlikler.Yonetici,
        "personel1" => Kimlikler.Personel1,
        "birimsizPersonel" => Kimlikler.BirimsizPersonel,
        "vatandasA" => Kimlikler.VatandasA,
        _ => Kimlikler.Girissiz
    };

    // [Theory] + [MemberData]: Aynı test metodunu yukarıdaki "Matris" tablosundaki HER satır için ayrı ayrı çalıştırır.
    [Theory]
    [MemberData(nameof(Matris))]
    public void ErisebilirMi_YetkiMatrisineUyar(string kullanici, int kayitNo, bool beklenen)
    {
        var kayit = Tumu.Single(k => k.No == kayitNo); // Tumu dizisinden istenen kayıt no'lu kaydı tekil olarak bulur.
        // Assert.Equal(beklenen, gercek): Beklenen sonuç ile ErisimKurallari.ErisebilirMi sonucunun birebir aynı olduğunu doğrular.
        Assert.Equal(beklenen, ErisimKurallari.ErisebilirMi(Kullanici(kullanici), kayit));
    }

    // [InlineData]: Test verilerini doğrudan öznitelik içinde verir (her satır ayrı bir test vakasıdır).
    [Theory]
    [InlineData("yonetici", new[] { 1, 2, 3 })]
    [InlineData("personel1", new[] { 1 })]
    [InlineData("birimsizPersonel", new int[0])]
    [InlineData("vatandasA", new[] { 1 })]
    [InlineData("girissiz", new int[0])]
    public void YetkiliOlanlar_ListeyiSinirlar(string kullanici, int[] beklenenNolar)
    {
        // Tumu listesini kullanıcının yetkisine göre filtreler (YetkiliOlanlar) ve kalan kayıtların numaralarını diziye çevirir.
        var sonuc = Tumu.AsQueryable().YetkiliOlanlar(Kullanici(kullanici)).Select(k => k.No).ToArray();
        Assert.Equal(beklenenNolar, sonuc); // Kullanıcının sadece yetkili olduğu kayıtları gördüğünü doğrular.
    }
    // BLOK ÖZETİ (ErisimKurallariTestleri): Tek kayıt erişimi (ErisebilirMi) ve liste filtreleme (YetkiliOlanlar)
    // kurallarının tüm roller (Yönetici, Personel, Birimsiz Personel, Vatandaş, Girişsiz) için hatasız çalıştığını doğrular.
}

/// <summary>H3-K1: Uygulamaya kayıtlı "KayitErisimi" policy'si gerçekten bu kuralı uyguluyor mu?</summary>
// IClassFixture<TestUygulamasi>: Testler için uygulamayı bellekte (in-memory) bir kez ayağa kaldırır, tüm testlerde ortak kullanır.
public class KayitErisimPolicyTestleri(TestUygulamasi uygulama) : IClassFixture<TestUygulamasi>
{
    // [Fact]: Parametresiz, tek senaryolu xUnit testi.
    [Fact]
    public async Task Policy_BaskaBiriminKaydini_Reddeder_KendiBiriminiKabulEder()
    {
        using var kapsam = uygulama.Services.CreateScope(); // DI (servis) kapsamı açar; bitince belleği temizler (using).
        var yetki = kapsam.ServiceProvider.GetRequiredService<IAuthorizationService>(); // ASP.NET Core yetki servisini alır.

        // Gerçek ASP.NET Core policy'sini ("KayitErisimi") 3 senaryo için çalıştırır:
        var kendiBirimi = await yetki.AuthorizeAsync(Kimlikler.Personel1, new OrnekKayit(1, "vA", 1), Politikalar.KayitErisimi);
        var baskaBirim = await yetki.AuthorizeAsync(Kimlikler.Personel1, new OrnekKayit(2, "vB", 2), Politikalar.KayitErisimi);
        var baskaVatandas = await yetki.AuthorizeAsync(Kimlikler.VatandasA, new OrnekKayit(2, "vB", 2), Politikalar.KayitErisimi);

        Assert.True(kendiBirimi.Succeeded);   // Personel kendi biriminin kaydına erişebilir (true).
        Assert.False(baskaBirim.Succeeded);   // Başka birimin kaydına erişimi reddedilir (false).
        Assert.False(baskaVatandas.Succeeded); // Vatandaş başka vatandaşın kaydına erişemez (false).
    }
    // BLOK ÖZETİ (KayitErisimPolicyTestleri): Program.cs / KimlikKurulumu'na bağlı gerçek ASP.NET Core "KayitErisimi"
    // politikasının başka birime ve başka vatandaşın kaydına erişimi reddettiğini entegrasyon testiyle kanıtlar.
}

/// <summary>H3-K1: CSRF koruması ve güvenlik başlıkları.</summary>
public class CsrfVeBaslikTestleri(TestUygulamasi uygulama) : IClassFixture<TestUygulamasi>
{
    // CSRF TESTİ: Form doğrulama jetonu (Anti-Forgery Token) olmadan POST gönderilirse 400 BadRequest dönmeli!
    [Theory]
    [InlineData("/Hesap/Giris")] // 1. deneme: Giriş endpoint'i
    [InlineData("/Hesap/Kayit")] // 2. deneme: Kayıt endpoint'i
    [InlineData("/Hesap/Cikis")] // 3. deneme: Çıkış endpoint'i
    public async Task JetonsuzPost_400Alir(string adres)
    {
        // Sahte HTTP istemcisiyle (Istemci) CSRF jetonu OLMADAN doğrudan POST isteği atar:
        var yanit = await uygulama.Istemci().PostAsync(adres, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Eposta"] = "vatandas@test.local",
            ["Parola"] = TestUygulamasi.TestParolasi
        }));

        Assert.Equal(HttpStatusCode.BadRequest, yanit.StatusCode); // Sunucunun 400 BadRequest döndüğünü doğrular.
    }

    // NORMAL AKIŞ TESTİ: Güvenlik korumaları açıkken gerçek (jetonlu) girişin bozulmadığını doğrular.
    [Fact]
    public async Task KorumalarAcikken_NormalGirisAkisi_Calisir()
    {
        var yanit = await FormYardimcisi.GirisYapAsync(uygulama.Istemci(), "vatandas@test.local"); // Jetonlu normal giriş yapar.
        Assert.Equal(HttpStatusCode.Redirect, yanit.StatusCode); // Başarılı girişte yönlendirme (302 Redirect) bekler.
    }

    // GÜVENLİK BAŞLIKLARI TESTİ: HTTP yanıtında koruyucu tarayıcı başlıklarının geldiğini doğrular.
    [Fact]
    public async Task Yanit_GuvenlikBasliklariniIcerir()
    {
        var yanit = await uygulama.Istemci().GetAsync("/"); // Ana sayfaya GET isteği atar.

        Assert.Equal("nosniff", yanit.Headers.GetValues("X-Content-Type-Options").Single());          // MIME koklamasını engeller
        Assert.Equal("DENY", yanit.Headers.GetValues("X-Frame-Options").Single());                    // Clickjacking (iframe) engeller
        Assert.Contains("frame-ancestors 'none'", yanit.Headers.GetValues("Content-Security-Policy").Single()); // CSP iframe koruması
        Assert.True(yanit.Headers.Contains("Referrer-Policy"));                                       // Yönlendiren URL gizliliği
    }
    // BLOK ÖZETİ (CsrfVeBaslikTestleri): Jetonsuz POST'ların 400 ile engellendiğini (CSRF koruması),
    // normal jetonlu girişin çalıştığını ve tüm HTTP güvenlik başlıklarının yanıtta bulunduğunu doğrular.
}

/// <summary>Giriş sınırı 3 istek/dk olan ayrı uygulama (diğer testlerin sayacını etkilemez).</summary>
// KALITIM: TestUygulamasi'ndan miras alır; sadece hız sınırı ayarını 3 istek / 60 saniye olarak override eder.
public sealed class DusukSinirliUygulama : TestUygulamasi
{
    protected override IDictionary<string, string?> EkAyarlar => new Dictionary<string, string?>
    {
        ["IstekSiniri:giris:Limit"] = "3",         // Dakikada en fazla 3 giriş denemesi
        ["IstekSiniri:giris:PencereSaniye"] = "60" // Zaman penceresi: 60 saniye
    };
}

/// <summary>H3-K1: Yoğun istek belirlenen sınırda 429 alıyor.</summary>
public class IstekSiniriTestleri(DusukSinirliUygulama uygulama) : IClassFixture<DusukSinirliUygulama>
{
    // RATE LIMIT (HIZ SINIRI) TESTİ: 3 denemeden sonra 4. POST isteği 429 TooManyRequests + Retry-After dönmeli!
    [Fact]
    public async Task Giris_SiniriAsinca_429VeRetryAfterDoner()
    {
        var istemci = uygulama.Istemci(); // Test HTTP istemcisini oluşturur.
        for (var i = 0; i < 3; i++)       // İlk 3 yanlış giriş denemesini sırayla gönderir:
        {
            var izinli = await FormYardimcisi.GirisYapAsync(istemci, "vatandas@test.local", "YanlisParola9");
            Assert.Equal(HttpStatusCode.OK, izinli.StatusCode); // İlk 3 deneme henüz limiti aşmadığı için 200 OK döner.
        }

        // 4. deneme artık 3 istek/dk sınırını aşar:
        var reddedilen = await FormYardimcisi.GirisYapAsync(istemci, "vatandas@test.local", "YanlisParola9");

        Assert.Equal(HttpStatusCode.TooManyRequests, reddedilen.StatusCode); // 429 TooManyRequests döndüğünü doğrular.
        Assert.True(reddedilen.Headers.Contains("Retry-After"));             // Kaç saniye beklemesi gerektiğini bildiren başlık var mı?
        // Sayfayı görüntülemek (GET) sınırlanmaz; yalnız giriş denemesi (POST) sayılır:
        Assert.Equal(HttpStatusCode.OK, (await istemci.GetAsync("/Hesap/Giris")).StatusCode);
    }
    // BLOK ÖZETİ (IstekSiniriTestleri): Kaba kuvvet (brute-force) saldırılarına karşı hız sınırının (Rate Limiting)
    // 4. POST isteğinde 429 + Retry-After döndürdüğünü, fakat GET ile sayfa görüntülemeyi engellemediğini doğrular.
}
