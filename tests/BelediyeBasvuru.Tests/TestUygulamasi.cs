
using System.Net;
using Microsoft.AspNetCore.DataProtection;
using System.Text.RegularExpressions;
using BelediyeBasvuru.Core.Entities;
using BelediyeBasvuru.Core.Yetki;
using BelediyeBasvuru.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace BelediyeBasvuru.Tests;

/// <summary>
/// Uygulamayı bellek içi SQLite ile çalıştırır.
/// Gerçek Identity kullanılır.
/// </summary>
public class TestUygulamasi : WebApplicationFactory<Program>
{
    public const string TestParolasi = "TestParola1";

    private readonly SqliteConnection _baglanti =
        new("DataSource=:memory:");

    protected virtual IDictionary<string, string?> EkAyarlar =>
        new Dictionary<string, string?>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Veritabani:BaslangictaHazirla", "false");
        // Testlerde bütün istekler aynı "IP"den gelir; sınır testi dışındaki testler 429'a takılmasın.
        foreach (var politika in new[] { "giris", "basvuru", "sorgu" })
        {
            builder.UseSetting($"IstekSiniri:{politika}:Limit", "10000");
        }

        foreach (var (anahtar, deger) in EkAyarlar)
        {
            builder.UseSetting(anahtar, deger);
        }

        builder.ConfigureServices(services =>
        {
            // SQL Server kaydını kaldır, aynı AppDbContext'i SQLite ile kaydet.
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();

            services.AddDbContext<AppDbContext>(
                o => o.UseSqlite(_baglanti));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        _baglanti.Open();

        var host = base.CreateHost(builder);

        using var kapsam = host.Services.CreateScope();

        var db = kapsam.ServiceProvider
            .GetRequiredService<AppDbContext>();

        db.Database.EnsureCreated();

        // Test personelinin bağlı olacağı birimi oluştur.
        if (!db.Birimler.Any(b => b.Id == 1))
        {
            db.Birimler.Add(new Birim
            {
                Id = 1,
                Ad = "Test Birimi",
                AktifMi = true
            });

            db.SaveChanges();
        }

        var userManager = kapsam.ServiceProvider
            .GetRequiredService<UserManager<Kullanici>>();

        HesapOlustur(
            userManager,
            "yonetici@test.local",
            Roller.Yonetici,
            null);

        HesapOlustur(
            userManager,
            "personel1@test.local",
            Roller.BirimPersoneli,
            1);

        HesapOlustur(
            userManager,
            "birimsiz-personel@test.local",
            Roller.BirimPersoneli,
            null);

        HesapOlustur(
            userManager,
            "vatandas@test.local",
            Roller.Vatandas,
            null);

        return host;
    }

    private static void HesapOlustur(
        UserManager<Kullanici> userManager,
        string eposta,
        string rol,
        int? birimId)
    {
        var kullanici = userManager
            .FindByEmailAsync(eposta)
            .GetAwaiter()
            .GetResult();

        // Hesap yoksa oluştur.
        if (kullanici == null)
        {
            kullanici = new Kullanici
            {
                UserName = eposta,
                Email = eposta,
                AdSoyad = eposta,
                BirimId = birimId
            };

            var sonuc = userManager
                .CreateAsync(kullanici, TestParolasi)
                .GetAwaiter()
                .GetResult();

            if (!sonuc.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ",
                        sonuc.Errors.Select(h => h.Description)));
            }
        }

        // Rol zaten varsa tekrar ekleme.
        var roldeMi = userManager
            .IsInRoleAsync(kullanici, rol)
            .GetAwaiter()
            .GetResult();

        if (!roldeMi)
        {
            var sonuc = userManager
                .AddToRoleAsync(kullanici, rol)
                .GetAwaiter()
                .GetResult();

            if (!sonuc.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ",
                        sonuc.Errors.Select(h => h.Description)));
            }
        }
    }

    /// <summary>
    /// Yönlendirmeleri otomatik izlemeyen istemci.
    /// </summary>
    public HttpClient Istemci() =>
        CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _baglanti.Dispose();
        }
    }
}

/// <summary>
/// Form istekleri için CSRF yardımcıları.
/// </summary>
public static partial class FormYardimcisi
{
    [GeneratedRegex(
        "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex JetonDeseni();

    public static async Task<string> JetonAlAsync(
        HttpClient istemci,
        string adres)
    {
        var html = await istemci.GetStringAsync(adres);

        var eslesme = JetonDeseni().Match(html);

        Assert.True(
            eslesme.Success,
            $"{adres} sayfasında CSRF jetonu bulunamadı.");

        return WebUtility.HtmlDecode(eslesme.Groups[1].Value);
    }

    public static async Task<HttpResponseMessage> GonderAsync(
        HttpClient istemci,
        string sayfa,
        string hedef,
        IDictionary<string, string> alanlar)
    {
        var jeton = await JetonAlAsync(istemci, sayfa);

        var tumAlanlar = new Dictionary<string, string>(alanlar)
        {
            ["__RequestVerificationToken"] = jeton
        };

        return await istemci.PostAsync(
            hedef,
            new FormUrlEncodedContent(tumAlanlar));
    }

    public static async Task<HttpResponseMessage> GirisYapAsync(
        HttpClient istemci,
        string eposta,
        string parola = TestUygulamasi.TestParolasi)
    {
        return await GonderAsync(
            istemci,
            "/Hesap/Giris",
            "/Hesap/Giris",
            new Dictionary<string, string>
            {
                ["Eposta"] = eposta,
                ["Parola"] = parola
            });
    }
}
