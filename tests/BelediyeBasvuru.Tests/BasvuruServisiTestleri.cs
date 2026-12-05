using BelediyeBasvuru.Core.DTOs;
using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Core.Interfaces;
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

    // ===== H4-K3 (#39): gerçek serviste sahiplik ve durum geçmişi =====

    [Fact]
    public async Task Basvurularim_VeDetay_YalnizSahibineVeGercekGecmisle()
    {
        using var db = SqliteBaglami();
        var servis = new BasvuruService(db);
        var denetim = new BasvuruDenetimi(db);

        var kendi = servis.BasvuruOlustur(GecerliDto());
        var baskasininDto = GecerliDto();
        baskasininDto.KullaniciId = "baska-vatandas-id";
        servis.BasvuruOlustur(baskasininDto);

        var kayit = servis.BasvuruGetirById(kendi)!;
        await denetim.KaydetAsync(kayit.TakipNo, "vatandas-id", null,
            new BasvuruDurumIzi(BasvuruDurumu.Yeni, null, null, "Vatandas"), null);
        await denetim.KaydetAsync(kayit.TakipNo, "Sistem", BasvuruDurumu.Yeni,
            new BasvuruDurumIzi(BasvuruDurumu.Atandi, 1, "Otomatik atama", "Sistem"), null);

        var liste = servis.KullaniciBasvurulariniGetir("vatandas-id");
        var detay = servis.VatandasBasvuruDetayGetir(kendi, "vatandas-id");
        var baskasi = servis.VatandasBasvuruDetayGetir(kendi, "baska-vatandas-id");

        Assert.Equal(kendi, Assert.Single(liste.Kayitlar).Id);
        Assert.Null(baskasi);
        Assert.NotNull(detay);
        Assert.Equal(2, detay!.DurumGecmisi.Count);
        Assert.Equal(BasvuruDurumu.Yeni, detay.DurumGecmisi[1].EskiDurum);
        Assert.Equal(KullaniciRolu.Sistem, detay.DurumGecmisi[1].IslemYapanRol);
        Assert.Empty(servis.KullaniciBasvurulariniGetir("").Kayitlar);
    }

    [Fact]
    public async Task AnonimTakipSorgula_DogruTelefonla_NotsuzGecmis_YanlisTelefonlaNull()
    {
        using var db = SqliteBaglami();
        var servis = new BasvuruService(db);
        var kayit = servis.BasvuruGetirById(servis.BasvuruOlustur(GecerliDto()))!;
        await new BasvuruDenetimi(db).KaydetAsync(kayit.TakipNo, "personel", BasvuruDurumu.Yeni,
            new BasvuruDurumIzi(BasvuruDurumu.Atandi, 1, "İç not: vatandaşı ara", "BirimPersoneli"), null);

        var sonuc = servis.AnonimTakipSorgula(kayit.TakipNo.ToLowerInvariant(), "4567");

        Assert.NotNull(sonuc);
        Assert.Null(Assert.Single(sonuc!.DurumGecmisi).Gerekce);
        Assert.Null(servis.AnonimTakipSorgula(kayit.TakipNo, "0000"));
        Assert.Null(servis.AnonimTakipSorgula("BLD-2026-999999-9", "4567"));
    }

    // ===== H3-K4 (#38): eşzamanlı güncelleme ve çift gönderim =====

    private static int AtanmisBasvuru(BasvuruService servis)
    {
        var id = servis.BasvuruOlustur(GecerliDto());
        var atama = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
        {
            BasvuruId = id,
            HedefDurum = BasvuruDurumu.Atandi,
            HedefBirimId = 1,
            IslemYapanRol = KullaniciRolu.Sistem
        });
        Assert.True(atama.Basarili, atama.Mesaj);
        return id;
    }

    [Fact]
    public void DurumGuncelle_EskiEkranlaGelirse_ReddedilirVeDurumDegismez()
    {
        using var db = SqliteBaglami();
        var servis = new BasvuruService(db);
        var id = AtanmisBasvuru(servis);

        // Personel A "Atandı" görürken işleme aldı.
        var a = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
        {
            BasvuruId = id, HedefDurum = BasvuruDurumu.Islemde, IslemYapanRol = KullaniciRolu.BirimPersoneli,
            Gerekce = "Ekip yönlendirildi", BeklenenDurum = BasvuruDurumu.Atandi
        });
        // Personel B de aynı eski ekrandan ("Atandı") reddetmeye çalışıyor.
        var b = servis.BasvuruDurumGuncelle(new DurumGuncelleDto
        {
            BasvuruId = id, HedefDurum = BasvuruDurumu.Reddedildi, IslemYapanRol = KullaniciRolu.BirimPersoneli,
            Gerekce = "Mükerrer başvuru", BeklenenDurum = BasvuruDurumu.Atandi
        });
        db.ChangeTracker.Clear();

        Assert.True(a.Basarili, a.Mesaj);
        Assert.False(b.Basarili);
        Assert.Equal(BasvuruService.EszamanliGuncellemeMesaji, b.Mesaj);
        Assert.Equal(BasvuruDurumu.Islemde, servis.BasvuruGetirById(id)!.Durum);
    }

    [Fact]
    public void DurumSutunu_EszamanlilikBelirteci_ArayaGirenYazmaSessizceEzilmez()
    {
        // İki ayrı DbContext, aynı veritabanı: iki ayrı web isteği gibi.
        var baglanti = new SqliteConnection("DataSource=:memory:");
        baglanti.Open();
        var secenek = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(baglanti).Options;
        using var db1 = new AppDbContext(secenek);
        db1.Database.EnsureCreated();
        using var db2 = new AppDbContext(secenek);

        var id = AtanmisBasvuru(new BasvuruService(db1));
        var ikinciIstegininOkudugu = db2.Basvurular.Single(b => b.Id == id); // "Atandi" okundu

        var sonuc = new BasvuruService(db1).BasvuruDurumGuncelle(new DurumGuncelleDto
        {
            BasvuruId = id, HedefDurum = BasvuruDurumu.Islemde, IslemYapanRol = KullaniciRolu.BirimPersoneli,
            Gerekce = "Ekip yönlendirildi"
        });
        Assert.True(sonuc.Basarili, sonuc.Mesaj);

        ikinciIstegininOkudugu.Durum = BasvuruDurumu.Reddedildi.ToString();
        Assert.Throws<DbUpdateConcurrencyException>(() => db2.SaveChanges());
    }

    [Fact]
    public void CiftGonderim_AyniVatandasAyniMetin_IlkKaydiBulur_FarkliMetinBulmaz()
    {
        using var db = SqliteBaglami();
        var servis = new BasvuruService(db);
        var dto = GecerliDto();
        var id = servis.BasvuruOlustur(dto);
        var pencere = TimeSpan.FromMinutes(2);

        Assert.Equal(id, servis.YakinZamandaAyniBasvuru("vatandas-id", dto.Baslik + "  ", dto.Aciklama, pencere)!.Id);
        Assert.Null(servis.YakinZamandaAyniBasvuru("baska-vatandas-id", dto.Baslik, dto.Aciklama, pencere));
        Assert.Null(servis.YakinZamandaAyniBasvuru("vatandas-id", "Başka bir konu başlığı", dto.Aciklama, pencere));
        Assert.Null(servis.YakinZamandaAyniBasvuru("vatandas-id", dto.Baslik, dto.Aciklama, TimeSpan.FromMinutes(-1)));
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
