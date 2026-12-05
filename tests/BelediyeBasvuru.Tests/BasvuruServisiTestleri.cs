using BelediyeBasvuru.Core.DTOs;
using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Infrastructure.Data;
using BelediyeBasvuru.Infrastructure.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BelediyeBasvuru.Tests;

/// <summary>
/// H2-K3 (#30): gerçek EF Core BasvuruService'in kalıcı kayıt kuralları.
/// SQLite testleri her makinede çalışır; SQL Server testi sütun uzunluklarını da denetler
/// (SQLite HasMaxLength'i uygulamadığı için 500 karakter taşmasını yalnız SQL Server yakalar).
/// </summary>
public class BasvuruServisiTestleri
{
    private static BasvuruOlusturDto GecerliDto(string? adres = null) => new()
    {
        KullaniciId = "vatandas-id",
        AdSoyad = "Deneme Vatandaş",
        Telefon = "05321234567",
        Eposta = "deneme@ornek.test",
        KategoriId = 1,
        MahalleId = 101,
        Baslik = "Sokak lambası yanmıyor",
        Aciklama = "Okul önündeki direğin lambası iki gündür yanmıyor.",
        AdresTarifi = adres,
        KvkkOnayi = true
    };

    private static AppDbContext SqliteBaglami()
    {
        var baglanti = new SqliteConnection("DataSource=:memory:");
        baglanti.Open();
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(baglanti).Options);
        db.Database.EnsureCreated();
        return db;
    }

    [Fact]
    public void BasvuruOlustur_KaliciKayit_TakipNoVeAlanlarGeriOkunur()
    {
        using var db = SqliteBaglami();
        var servis = new BasvuruService(db);

        var id = servis.BasvuruOlustur(GecerliDto("Atatürk Bulvarı No:14"));
        db.ChangeTracker.Clear();
        var kayit = servis.BasvuruGetirById(id)!;

        Assert.Matches(@"^BLD-\d{4}-\d{6}-\d$", kayit.TakipNo);
        Assert.Equal(BasvuruDurumu.Yeni, kayit.Durum);
        Assert.Equal(101, kayit.MahalleId);
        Assert.Equal("Atatürk Bulvarı No:14", kayit.AdresTarifi);
        Assert.Equal("vatandas-id", kayit.KullaniciId);
        Assert.Equal(id, servis.BasvuruGetirByTakipNo(kayit.TakipNo.ToLowerInvariant())!.Id);
        Assert.DoesNotContain(db.Basvurular, b => b.TakipNo.StartsWith("TMP-"));
    }

    [Theory]
    [InlineData(999, 101)] // tanımsız kategori
    [InlineData(1, 999)]   // tanımsız mahalle
    public void BasvuruOlustur_TanimsizKategoriVeyaMahalle_KayitAcilmaz(int kategoriId, int mahalleId)
    {
        using var db = SqliteBaglami();
        var servis = new BasvuruService(db);
        var dto = GecerliDto();
        dto.KategoriId = kategoriId;
        dto.MahalleId = mahalleId;

        Assert.Throws<ArgumentException>(() => servis.BasvuruOlustur(dto));
        Assert.Empty(db.Basvurular);
    }

    [Fact]
    public void BasvuruOlustur_AdresSinirAsilirsa_KayitAcilmaz()
    {
        using var db = SqliteBaglami();
        var servis = new BasvuruService(db);

        Assert.Throws<ArgumentException>(() =>
            servis.BasvuruOlustur(GecerliDto(new string('x', BasvuruDogrulamaKurallari.EnUzunAdres + 1))));
        Assert.Empty(db.Basvurular);
    }

    [SkippableFact]
    public async Task SqlServer_EnUzunAdresle_KayitVeAtamaKaydedilir()
    {
        var baglanti = VeritabaniOrtami.BaglantiyiAlVeyaAtla();
        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(baglanti)
        {
            InitialCatalog = $"BelediyeBasvuru_Test_{Guid.NewGuid():N}"
        };
        await using var db = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(builder.ConnectionString).Options);
        try
        {
            await db.Database.MigrateAsync();
            var servis = new BasvuruService(db);
            var adres = new string('x', BasvuruDogrulamaKurallari.EnUzunAdres);

            // Formun izin verdiği en uzun adres + "M:101;B:1|" ön eki Konum (500) sütununa sığmalı.
            var id = servis.BasvuruOlustur(GecerliDto(adres));
            var atama = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = id,
                HedefDurum = BasvuruDurumu.Atandi,
                HedefBirimId = 1,
                IslemYapanRol = KullaniciRolu.Sistem
            });
            db.ChangeTracker.Clear();
            var kayit = servis.BasvuruGetirById(id)!;

            Assert.True(atama.Basarili, atama.Mesaj);
            Assert.Equal(BasvuruDurumu.Atandi, kayit.Durum);
            Assert.Equal(1, kayit.BirimId);
            Assert.Equal(adres, kayit.AdresTarifi);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
