using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BelediyeBasvuru.Core.DTOs;
using BelediyeBasvuru.Core.Entities;
using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Core.Interfaces;
using BelediyeBasvuru.Core.Sabitler;
using BelediyeBasvuru.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BelediyeBasvuru.Infrastructure.Services;

/// <summary>
/// H2-K3: Gerçek EF Core (AppDbContext) tabanlı başvuru servisi.
/// Veritabanı katmanı ile durum geçiş kurallarını (BasvuruGecisKurallari) bütünleştirir.
/// </summary>
public class BasvuruService : IBasvuruService
{
    private readonly AppDbContext _db;

    public BasvuruService(AppDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public List<BasvuruDetayDto> TumBasvurulariGetir()
    {
        return _db.Basvurular
            .AsNoTracking()
            .OrderByDescending(b => b.Id)
            .ToList()
            .Select(DtoyaDonustur)
            .ToList();
    }

    public BasvuruDetayDto? BasvuruGetirById(int id)
    {
        var kayit = _db.Basvurular
            .AsNoTracking()
            .FirstOrDefault(b => b.Id == id);

        return kayit is null ? null : DtoyaDonustur(kayit);
    }

    public BasvuruDetayDto? BasvuruGetirByTakipNo(string takipNo)
    {
        if (string.IsNullOrWhiteSpace(takipNo))
            return null;

        // Takip numaraları hep büyük harfle kaydedilir; sütunda ToUpper() olmadığı için indeks kullanılır.
        var temizTakipNo = takipNo.Trim().ToUpperInvariant();
        var kayit = _db.Basvurular
            .AsNoTracking()
            .FirstOrDefault(b => b.TakipNo == temizTakipNo);

        return kayit is null ? null : DtoyaDonustur(kayit);
    }

    public int BasvuruOlustur(BasvuruOlusturDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        // Sunucu tarafı doğrulama (H2-K3 #30): ekran zaten doğrular, servis de kendi başına güvenli olmalı.
        var dogrulama = BasvuruDogrulamaKurallari.OlusturmaDtoDogrula(dto);
        if (!dogrulama.Basarili)
            throw new ArgumentException(dogrulama.Mesaj, nameof(dto));

        if (BaslangicVerisi.Kategoriler.All(k => k.Id != dto.KategoriId))
            throw new ArgumentException("Tanımsız başvuru kategorisi.", nameof(dto));

        if (BaslangicVerisi.Mahalleler.All(m => m.Id != dto.MahalleId))
            throw new ArgumentException("Tanımsız mahalle.", nameof(dto));

        var kategoriAdi = BaslangicVerisi.KategoriAdi(dto.KategoriId);
        var geciciTakipNo = $"TMP-{Guid.NewGuid():N}"[..24];

        var entity = new Basvuru
        {
            TakipNo = geciciTakipNo,
            AdSoyad = (dto.AdSoyad ?? string.Empty).Trim(),
            Telefon = (dto.Telefon ?? string.Empty).Trim(),
            Email = (dto.Eposta ?? string.Empty).Trim(),
            Baslik = dto.Baslik.Trim(),
            Aciklama = dto.Aciklama.Trim(),
            Kategori = kategoriAdi,
            Konum = KonumMetniOlustur(dto.MahalleId, null, dto.AdresTarifi),
            FotografYolu = FotografYoluBirlestir(dto.FotografYollari),
            Enlem = dto.Enlem,
            Boylam = dto.Boylam,
            Durum = BasvuruDurumu.Yeni.ToString(),
            OlusturulmaTarihi = DateTime.UtcNow,
            KullaniciId = dto.KullaniciId
        };

        // Takip no Id'den üretildiği için iki kayıt adımı var; ikisi tek işlemde: hata olursa
        // "TMP-..." numaralı yarım kayıt kalmaz.
        using var islem = _db.Database.BeginTransaction();

        _db.Basvurular.Add(entity);
        _db.SaveChanges();

        entity.TakipNo = $"BLD-{entity.OlusturulmaTarihi.Year}-{entity.Id:D6}-{entity.Id % 10}";
        _db.SaveChanges();

        islem.Commit();
        return entity.Id;
    }

    public int BasvuruOlustur(string tcKimlikNo, string adSoyad, string konu, string detay)
        => BasvuruOlustur(new BasvuruOlusturDto
        {
            TcKimlikNo = tcKimlikNo,
            AdSoyad = adSoyad,
            Baslik = konu,
            Aciklama = detay,
            KategoriId = 1,
            MahalleId = 101,
            KvkkOnayi = true
        });

    public IslemSonucu BasvuruDurumGuncelle(DurumGuncelleDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var kayit = _db.Basvurular.FirstOrDefault(b => b.Id == dto.BasvuruId);
        if (kayit is null)
        {
            return IslemSonucu.Hata($"Id={dto.BasvuruId} olan başvuru bulunamadı.");
        }

        var mevcutDto = DtoyaDonustur(kayit);

        // H3-K4 (#38) iyimser kilitleme, 1. katman: işlemi yapan eski bir ekrana bakıyorsa reddet.
        if (dto.BeklenenDurum.HasValue && dto.BeklenenDurum.Value != mevcutDto.Durum)
            return IslemSonucu.Hata(EszamanliGuncellemeMesaji);

        var dogrulama = BasvuruGecisKurallari.GecisiDogrula(mevcutDto.Durum, mevcutDto.BirimId, dto);
        if (!dogrulama.Basarili)
        {
            return dogrulama;
        }

        kayit.Durum = dto.HedefDurum.ToString();

        var hedefBirimId = dto.HedefDurum == BasvuruDurumu.Atandi && dto.HedefBirimId.HasValue
            ? dto.HedefBirimId
            : mevcutDto.BirimId;

        kayit.Konum = KonumMetniOlustur(mevcutDto.MahalleId, hedefBirimId, mevcutDto.AdresTarifi);

        // 2. katman: Durum sütunu eşzamanlılık belirteci (BasvuruConfiguration). UPDATE ... WHERE Durum = <okunan>
        // olur; okuma ile yazma arasında başka bir istek durumu değiştirdiyse hiçbir satır güncellenmez.
        try
        {
            _db.SaveChanges();
        }
        catch (DbUpdateConcurrencyException)
        {
            _db.ChangeTracker.Clear();
            return IslemSonucu.Hata(EszamanliGuncellemeMesaji);
        }

        return IslemSonucu.Basari($"Başvuru durumu '{dto.HedefDurum}' olarak güncellendi.");
    }

    public const string EszamanliGuncellemeMesaji =
        "Bu başvuru siz incelerken başka biri tarafından güncellendi. Sayfayı yenileyip güncel durumu görerek tekrar deneyiniz.";

    // Çift gönderim koruması (H3-K4 #38 / #37): aynı vatandaş aynı başlık ve açıklamayla kısa süre içinde
    // tekrar gönderirse yeni kayıt açılmaz, ilk kayıt döner.
    public BasvuruDetayDto? YakinZamandaAyniBasvuru(string kullaniciId, string baslik, string aciklama, TimeSpan pencere)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
            return null;

        var sinir = DateTime.UtcNow - pencere;
        var temizBaslik = (baslik ?? string.Empty).Trim();
        var temizAciklama = (aciklama ?? string.Empty).Trim();

        var kayit = _db.Basvurular
            .AsNoTracking()
            .Where(b => b.KullaniciId == kullaniciId && b.OlusturulmaTarihi >= sinir
                && b.Baslik == temizBaslik && b.Aciklama == temizAciklama)
            .OrderByDescending(b => b.Id)
            .FirstOrDefault();

        return kayit is null ? null : DtoyaDonustur(kayit);
    }

    // H4-K3 (#39): Takip No + Telefon son 4 hane ile kişisel verisiz güvenli anonim sorgu.
    // Yanlış takip no / telefon / bozuk biçim aynı sonucu (null) verir: hangisinin yanlış olduğu sızmaz.
    public AnonimTakipSonucuDto? AnonimTakipSorgula(string takipNo, string telefonSon4Hane)
    {
        var (gecerli, temizTakipNo, _) = BasvuruTakipKurallari.TakipNoDogrula(takipNo);
        if (!gecerli)
            return null;

        var kayit = _db.Basvurular
            .AsNoTracking()
            .FirstOrDefault(b => b.TakipNo == temizTakipNo);

        if (kayit is null || !BasvuruTakipKurallari.TelefonSon4HaneDogrula(kayit.Telefon, telefonSon4Hane))
            return null;

        var dto = DtoyaDonustur(kayit);
        return BasvuruTakipKurallari.AnonimSonucaDonustur(dto, DurumGecmisiniGetir(dto.TakipNo));
    }

    // H4-K3 (#39): Vatandaşın yalnız kendi başvuruları, sayfalı ve filtreli.
    public SayfaliBasvuruSonucuDto KullaniciBasvurulariniGetir(string kullaniciId, BasvurularimFiltreDto? filtre = null)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
            return BasvuruTakipKurallari.BasvurularimFiltreleVeSayfala(null, kullaniciId, filtre);

        var kendiKayitlari = _db.Basvurular
            .AsNoTracking()
            .Where(b => b.KullaniciId == kullaniciId)
            .ToList()
            .Select(DtoyaDonustur);

        return BasvuruTakipKurallari.BasvurularimFiltreleVeSayfala(kendiKayitlari, kullaniciId, filtre);
    }

    // H4-K3 (#39): Sahiplik kontrollü başvuru detayı ve gerçek durum geçmişi.
    public VatandasBasvuruDetayDto? VatandasBasvuruDetayGetir(int basvuruId, string kullaniciId)
    {
        var kayit = _db.Basvurular
            .AsNoTracking()
            .FirstOrDefault(b => b.Id == basvuruId);

        // Kayıt yok ve başkasının kaydı aynı sonucu verir (IDOR: varlık bilgisi sızmaz).
        if (kayit is null || !BasvuruTakipKurallari.SahiplikDogrula(kullaniciId, kayit.KullaniciId))
            return null;

        var dto = DtoyaDonustur(kayit);
        return new VatandasBasvuruDetayDto
        {
            Basvuru = dto,
            DurumGecmisi = DurumGecmisiniGetir(dto.TakipNo)
        };
    }

    /// <summary>
    /// Durum geçmişi DenetimKayitlari tablosundan okunur (H6-K1, BasvuruDenetimi): ekranlar ne yazdıysa o.
    /// Her satırın eski durumu bir önceki satırın yeni durumudur.
    /// </summary>
    private List<BasvuruHareketDto> DurumGecmisiniGetir(string takipNo)
    {
        var satirlar = new BasvuruDenetimi(_db).GecmisAsync(takipNo).GetAwaiter().GetResult();
        var hareketler = new List<BasvuruHareketDto>(satirlar.Count);
        BasvuruDurumu? onceki = null;

        foreach (var satir in satirlar)
        {
            hareketler.Add(new BasvuruHareketDto
            {
                EskiDurum = onceki,
                YeniDurum = satir.Iz.Durum,
                IslemYapanRol = Enum.TryParse<KullaniciRolu>(satir.Iz.YapanRol, ignoreCase: true, out var rol)
                    ? rol
                    : KullaniciRolu.Sistem,
                HedefBirimId = satir.Iz.BirimId,
                Gerekce = satir.Iz.Not,
                IslemTarihi = satir.ZamanUtc
            });
            onceki = satir.Iz.Durum;
        }

        return hareketler;
    }

    private static BasvuruDetayDto DtoyaDonustur(Basvuru b)
    {
        var kategori = BaslangicVerisi.Kategoriler
            .FirstOrDefault(k => string.Equals(k.Ad, b.Kategori, StringComparison.OrdinalIgnoreCase));

        var durum = DurumuCoz(b.Durum);
        var (mahalleId, kayitliBirimId, adresTarifi) = KonumMetniAyir(b.Konum);

        int? birimId = kayitliBirimId ?? (durum == BasvuruDurumu.Yeni ? null : kategori?.BirimId);

        return new BasvuruDetayDto
        {
            Id = b.Id,
            TakipNo = b.TakipNo,
            AdSoyad = b.AdSoyad,
            Telefon = string.IsNullOrWhiteSpace(b.Telefon) ? null : b.Telefon,
            KullaniciId = b.KullaniciId,
            KategoriId = kategori?.Id ?? 0,
            MahalleId = mahalleId,
            AdresTarifi = adresTarifi,
            Enlem = b.Enlem,
            Boylam = b.Boylam,
            BirimId = birimId,
            Konu = b.Baslik,
            Aciklama = b.Aciklama,
            Durum = durum,
            FotografYollari = FotografYollariAyir(b.FotografYolu),
            OlusturmaTarihi = b.OlusturulmaTarihi
        };
    }

    private static BasvuruDurumu DurumuCoz(string? hamDurum)
    {
        if (string.IsNullOrWhiteSpace(hamDurum) ||
            string.Equals(hamDurum, "Beklemede", StringComparison.OrdinalIgnoreCase))
        {
            return BasvuruDurumu.Yeni;
        }

        return Enum.TryParse<BasvuruDurumu>(hamDurum, ignoreCase: true, out var sonuc)
            ? sonuc
            : BasvuruDurumu.Yeni;
    }

    private static string? KonumMetniOlustur(int mahalleId, int? birimId, string? adresTarifi)
    {
        var temizAdres = string.IsNullOrWhiteSpace(adresTarifi) ? null : adresTarifi.Trim();
        var parcalar = new List<string>();

        if (mahalleId > 0)
            parcalar.Add($"M:{mahalleId}");

        if (birimId.HasValue && birimId.Value > 0)
            parcalar.Add($"B:{birimId.Value}");

        if (parcalar.Count == 0)
            return temizAdres;

        var ustBilgi = string.Join(";", parcalar);
        return temizAdres is null ? ustBilgi : $"{ustBilgi}|{temizAdres}";
    }

    private static (int MahalleId, int? BirimId, string? AdresTarifi) KonumMetniAyir(string? konum)
    {
        if (string.IsNullOrWhiteSpace(konum))
            return (0, null, null);

        if (konum.StartsWith("M:", StringComparison.Ordinal) || konum.StartsWith("B:", StringComparison.Ordinal))
        {
            var ayirici = konum.IndexOf('|');
            var ustBilgi = ayirici < 0 ? konum : konum[..ayirici];
            var adres = ayirici < 0 ? null : konum[(ayirici + 1)..];

            int mahalleId = 0;
            int? birimId = null;

            foreach (var parca in ustBilgi.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                if (parca.StartsWith("M:", StringComparison.Ordinal) &&
                    int.TryParse(parca[2..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var mId))
                {
                    mahalleId = mId;
                }
                else if (parca.StartsWith("B:", StringComparison.Ordinal) &&
                    int.TryParse(parca[2..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var bId))
                {
                    birimId = bId;
                }
            }

            return (mahalleId, birimId, string.IsNullOrWhiteSpace(adres) ? null : adres);
        }

        return (0, null, konum);
    }

    private static string? FotografYoluBirlestir(IEnumerable<string>? yollar)
    {
        if (yollar is null)
            return null;

        var temiz = yollar
            .Where(y => !string.IsNullOrWhiteSpace(y))
            .Select(y => y.Trim())
            .ToList();

        if (temiz.Count == 0)
            return null;

        var birlesik = string.Join(";", temiz);
        return birlesik.Length <= 500 ? birlesik : birlesik[..500];
    }

    private static List<string> FotografYollariAyir(string? fotografYolu)
    {
        if (string.IsNullOrWhiteSpace(fotografYolu))
            return new List<string>();

        return fotografYolu
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
    }
}

