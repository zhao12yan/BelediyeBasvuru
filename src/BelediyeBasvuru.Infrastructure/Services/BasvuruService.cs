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
/// H2-K3 & H4-K3: Gerçek EF Core (AppDbContext) tabanlı başvuru servisi.
/// Veritabanı katmanı ile durum geçiş ve güvenli takip kurallarını bütünleştirir.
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

        var temizTakipNo = takipNo.Trim().ToUpperInvariant();
        var kayit = _db.Basvurular
            .AsNoTracking()
            .FirstOrDefault(b => b.TakipNo.ToUpper() == temizTakipNo);

        return kayit is null ? null : DtoyaDonustur(kayit);
    }

    public int BasvuruOlustur(BasvuruOlusturDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (string.IsNullOrWhiteSpace(dto.Baslik))
            throw new ArgumentException("Başvuru başlığı boş olamaz.", nameof(dto));

        if (string.IsNullOrWhiteSpace(dto.Aciklama))
            throw new ArgumentException("Başvuru açıklaması boş olamaz.", nameof(dto));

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

        _db.Basvurular.Add(entity);
        _db.SaveChanges();

        entity.TakipNo = $"BLD-{entity.OlusturulmaTarihi.Year}-{entity.Id:D6}-{entity.Id % 10}";
        _db.SaveChanges();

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

        _db.SaveChanges();
        return IslemSonucu.Basari($"Başvuru durumu '{dto.HedefDurum}' olarak güncellendi.");
    }

    // H4-K3 (#39): Takip No + Telefon son 4 hane ile kişisel verisiz güvenli anonim sorgu
    public AnonimTakipSonucuDto? AnonimTakipSorgula(string takipNo, string telefonSon4Hane)
    {
        var (gecerli, temizTakipNo, _) = BasvuruTakipKurallari.TakipNoDogrula(takipNo);
        if (!gecerli)
            return null;

        var ustTakipNo = temizTakipNo.ToUpperInvariant();
        var kayit = _db.Basvurular
            .AsNoTracking()
            .FirstOrDefault(b => b.TakipNo.ToUpper() == ustTakipNo);

        if (kayit is null)
            return null;

        if (!BasvuruTakipKurallari.TelefonSon4HaneDogrula(kayit.Telefon, telefonSon4Hane))
            return null;

        var dto = DtoyaDonustur(kayit);
        var baslangicHareketi = new List<BasvuruHareketDto>
        {
            new BasvuruHareketDto
            {
                EskiDurum = null,
                YeniDurum = dto.Durum,
                IslemYapanRol = KullaniciRolu.Vatandas,
                Gerekce = "Başvuru oluşturuldu.",
                IslemTarihi = dto.OlusturmaTarihi
            }
        };

        return BasvuruTakipKurallari.AnonimSonucaDonustur(dto, baslangicHareketi);
    }

    // H4-K3 (#39): Vatandaşın kendi başvurularını sayfalı ve filtreli listeleme
    public SayfaliBasvuruSonucuDto KullaniciBasvurulariniGetir(string oturumTcKimlikNo, BasvurularimFiltreDto? filtre = null)
    {
        var tumDto = TumBasvurulariGetir();
        return BasvuruTakipKurallari.BasvurularimFiltreleVeSayfala(tumDto, oturumTcKimlikNo, filtre);
    }

    // H4-K3 (#39): Sahiplik kontrollü başvuru detayı ve durum geçmişi
    public VatandasBasvuruDetayDto? VatandasBasvuruDetayGetir(int basvuruId, string oturumTcKimlikNo)
    {
        var kayit = _db.Basvurular
            .AsNoTracking()
            .FirstOrDefault(b => b.Id == basvuruId);

        if (kayit is null)
            return null;

        var dto = DtoyaDonustur(kayit);
        if (!BasvuruTakipKurallari.SahiplikDogrula(oturumTcKimlikNo, dto.TcKimlikNo))
            return null;

        return new VatandasBasvuruDetayDto
        {
            Basvuru = dto,
            DurumGecmisi = new List<BasvuruHareketDto>
            {
                new BasvuruHareketDto
                {
                    EskiDurum = null,
                    YeniDurum = dto.Durum,
                    IslemYapanRol = KullaniciRolu.Vatandas,
                    Gerekce = "Başvuru oluşturuldu.",
                    IslemTarihi = dto.OlusturmaTarihi
                }
            }
        };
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