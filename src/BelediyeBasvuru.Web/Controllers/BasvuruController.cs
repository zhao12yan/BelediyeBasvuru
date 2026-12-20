using BelediyeBasvuru.Infrastructure.Data;
using BelediyeBasvuru.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using System.Globalization;
using BelediyeBasvuru.Core.DTOs;
using BelediyeBasvuru.Core.Entities;
using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Core.Interfaces;
using BelediyeBasvuru.Core.Yetki;
using BelediyeBasvuru.Web.Guvenlik;
using BelediyeBasvuru.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BelediyeBasvuru.Web.Controllers;

/// <summary>
/// K2 (Süleyman Aydoğdu) vatandaş portalı ekranları — Razor + JavaScript.
///   /Basvuru/Olustur       4 adımlı başvuru formu + harita (yalnız giriş yapmış vatandaş, FR-10/11)
///   /Basvuru/Basarili      takip numarası ekranı
///   /Basvuru/Basvurularim  vatandaşın kendi başvuruları
///   /Basvuru/Detay/{no}    ayrıntı + fotoğraflar + durum geçmişi (sahip / aynı birim / yönetici)
///   /Basvuru/Sorgula       takip no + telefonun son 4 hanesi ile girişsiz sorgu (FR-20…23)
///   /Basvuru/Personel      birim personeli işlem paneli (yalnız kendi birimi, H3-K1)
///   /Basvuru/Fotograf      fotoğraf dosyası — yetki kontrolüyle (dosyalar web kökü dışında)
/// Veriler IBasvuruService üzerinden gelir (şimdilik bellek içi Mock; gerçek servis H2-K3 #30).
/// Oluşturma ve her durum değişikliği IBasvuruDenetimi ile veritabanına yazılır (H6-K1).
/// </summary>
public class BasvuruController(
    AppDbContext db, IHubContext<BildirimHub> hub, IBasvuruService basvurular,
    IDosyaDepolamaServisi dosyalar,
    IBasvuruDenetimi denetim,
    UserManager<Kullanici> kullanicilar,
    ILogger<BasvuruController> logger) : Controller
{
    private const int EnFazlaFotograf = 3;
    private const long EnBuyukFotograf = 5 * 1024 * 1024;
    private const string SistemKimligi = "Sistem";
    private static readonly TimeSpan CiftGonderimPenceresi = TimeSpan.FromMinutes(2);

    // ===== Vatandaş: başvuru oluştur =====

    [HttpGet]
    [Authorize(Policy = Politikalar.Vatandas)]
    public async Task<IActionResult> Olustur(int? kategoriId)
    {
        // Telefon, kayıtta verildiyse hazır gelsin; vatandaş değiştirebilir.
        var kullanici = await kullanicilar.GetUserAsync(User);
        return View(new BasvuruFormu { KategoriId = kategoriId, Telefon = kullanici?.PhoneNumber ?? string.Empty });
    }

    [HttpPost]
    [Authorize(Policy = Politikalar.Vatandas)]
    [EnableRateLimiting(IstekSinirlari.Basvuru)]
    [RequestSizeLimit(20 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 20 * 1024 * 1024)]
    public async Task<IActionResult> Olustur(BasvuruFormu form, CancellationToken iptal)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, iptal);
        var kategori = db.Hizmetler.FirstOrDefault(k => k.Id == form.KategoriId && k.AktifMi && k.Birim.AktifMi);
        if (form.KategoriId is not null && kategori is null)
            ModelState.AddModelError(nameof(form.KategoriId), "Listeden bir kategori seçiniz.");

        var mahalle = PortalSecenekleri.Mahalleler.FirstOrDefault(m => m.Id == form.MahalleId);
        if (form.MahalleId is not null && (mahalle is null || !PortalSecenekleri.BatmanIcindeMi(mahalle.Enlem, mahalle.Boylam)))
            ModelState.AddModelError(nameof(form.MahalleId), "Listeden Batman içindeki bir mahalle / bölge seçiniz.");

        // Konum (FR-11): haritadan nokta seçildiyse o nokta, seçilmediyse mahallenin merkezi.
        var konum = KonumuOku(form);

        var fotograflar = form.Fotograflar.Where(f => f.Length > 0).ToList();
        if (fotograflar.Count > EnFazlaFotograf)
            ModelState.AddModelError(nameof(form.Fotograflar), "En fazla 3 fotoğraf yükleyebilirsiniz.");
        foreach (var f in fotograflar)
        {
            if (f.Length > EnBuyukFotograf || !await FotografMiAsync(f, iptal))
            {
                ModelState.AddModelError(nameof(form.Fotograflar),
                    $"{Path.GetFileName(f.FileName)}: Fotoğraflar JPG, PNG veya WebP olmalı ve 5 MB'ı aşmamalıdır.");
            }
        }

        if (!ModelState.IsValid || kategori is null || mahalle is null)
        {
            return View(form);
        }

        // Çift gönderim koruması (#37/#38): tarayıcıda düğme zaten kilitlenir (portal.js); sunucu da aynı
        // vatandaşın 2 dakika içindeki aynı başlık + açıklamalı ikinci gönderimini yeni kayıt saymaz.
        var oncekiKayit = basvurular.YakinZamandaAyniBasvuru(
            kullanicilar.GetUserId(User)!, form.Baslik, form.Aciklama, CiftGonderimPenceresi);
        if (oncekiKayit is not null)
        {
            TempData["BasvuruBilgi"] = "Bu başvuru az önce alınmıştı; ikinci kez kaydedilmedi.";
            return RedirectToAction(nameof(Basarili), new { takipNo = oncekiKayit.TakipNo });
        }

        // Fotoğrafları web kökü dışına GUID adla kaydet (FR-13). Biri başarısız olursa kaydedilenleri geri al.
        var yollar = new List<string>();
        var tamamlandi = false;
        try
        {
            try
            {
                foreach (var f in fotograflar)
                {
                    await using var akis = f.OpenReadStream();
                    yollar.Add(await dosyalar.KaydetAsync(akis, f.FileName, IcerikTuru(f.FileName), f.Length, iptal));
                }
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(form.Fotograflar), ex.Message);
                return View(form);
            }

            var kullanici = await kullanicilar.GetUserAsync(User);
            var kullaniciId = kullanicilar.GetUserId(User)!;
            int id;
            try
            {
                id = basvurular.BasvuruOlustur(new BasvuruOlusturDto
                {
                    KullaniciId = kullaniciId,
                    AdSoyad = kullanici?.AdSoyad,
                    Eposta = kullanici?.Email,
                    Telefon = form.Telefon,
                    KategoriId = kategori.Id,
                    Baslik = form.Baslik.Trim(),
                    Aciklama = form.Aciklama.Trim(),
                    MahalleId = mahalle.Id,
                    AdresTarifi = string.IsNullOrWhiteSpace(form.AdresTarifi) ? null : form.AdresTarifi.Trim(),
                    Enlem = konum?.Enlem ?? mahalle.Enlem,
                    Boylam = konum?.Boylam ?? mahalle.Boylam,
                    FotografYollari = yollar,
                    KvkkOnayi = form.KvkkOnayi
                });
            }
            catch (ArgumentException ex)
            {
                // Servis doğrulaması reddetti (ör. boşluklar kırpılınca açıklama 20 karakterin altına düştü):
                // kaydedilen fotoğrafları geri al, formu hatayla geri göster.
                ModelState.AddModelError(string.Empty, ex.Message.Split(" (Parameter")[0]);
                return View(form);
            }

            var kayit = basvurular.BasvuruGetirById(id)!;
            await denetim.KaydetAsync(kayit.TakipNo, kullaniciId, null,
                new BasvuruDurumIzi(BasvuruDurumu.Yeni, null, null, Roller.Vatandas), Ip(), iptal);

            // Otomatik atama (FR-30, basit hâli): kategorinin birimine Sistem olarak ata.
            // Ayrıntılı atama kuralları: H3-K3 #34.
            var atama = basvurular.BasvuruDurumGuncelle(new DurumGuncelleDto
            {
                BasvuruId = id,
                HedefDurum = BasvuruDurumu.Atandi,
                HedefBirimId = kategori.BirimId,
                IslemYapanRol = KullaniciRolu.Sistem
            });
            if (atama.Basarili)
            {
                await denetim.KaydetAsync(kayit.TakipNo, SistemKimligi, BasvuruDurumu.Yeni,
                    new BasvuruDurumIzi(BasvuruDurumu.Atandi, kategori.BirimId, null, SistemKimligi), Ip(), iptal);
            }
            else
            {
                logger.LogWarning("Başvuru {Id} otomatik atanamadı: {Mesaj}", id, atama.Mesaj);
            }

            await Tamamla(kayit, atama.Basarili ? BasvuruDurumu.Atandi : BasvuruDurumu.Yeni, kategori.BirimId);
            tamamlandi = true;
            return RedirectToAction(nameof(Basarili), new { takipNo = kayit.TakipNo });
        }
        finally
        {
            if (!tamamlandi)
            {
                foreach (var yol in yollar)
                {
                    try { await dosyalar.SilAsync(yol, CancellationToken.None); }
                    catch (Exception ex) { logger.LogWarning(ex, "Kaydedilemeyen başvurunun fotoğrafı silinemedi: {Yol}", yol); }
                }
            }
        }
    }

    [HttpGet]
    [Authorize(Policy = Politikalar.Vatandas)]
    public IActionResult Basarili(string? takipNo)
    {
        // Yalnız başvurunun sahibi kendi takip numarasının ekranını görür.
        var kayit = takipNo is null ? null : basvurular.BasvuruGetirByTakipNo(takipNo);
        if (kayit is null || kayit.KullaniciId != kullanicilar.GetUserId(User))
            return NotFound();
        return View(kayit);
    }

    // ===== Vatandaş: Başvurularım + ayrıntı =====

    [HttpGet]
    [Authorize(Policy = Politikalar.Vatandas)]
    public IActionResult Basvurularim()
    {
        var kullaniciId = kullanicilar.GetUserId(User);
        var liste = basvurular.TumBasvurulariGetir()
            .Where(b => kullaniciId is not null && b.KullaniciId == kullaniciId)
            .OrderByDescending(b => b.OlusturmaTarihi)
            .ToList();
        return View(liste);
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Detay(string? id, CancellationToken iptal)
    {
        var kayit = string.IsNullOrWhiteSpace(id) ? null : basvurular.BasvuruGetirByTakipNo(id.Trim());
        // Kayıt yoksa da yetkisizse de 404: başkasının takip numarasının var olup olmadığı sızmaz.
        if (kayit is null || !ErisimKurallari.ErisebilirMi(User, kayit))
            return NotFound();

        return View(new BasvuruDetaySayfasi(kayit, await denetim.GecmisAsync(kayit.TakipNo, iptal)));
    }

    /// <summary>
    /// Fotoğraf dosyası. Dosyalar web kökü dışında durur; burada kayda erişim hakkı (sahip / aynı birim /
    /// yönetici, H3-K1) kontrol edilip akış döndürülür. Sıra numarası kullanılır, yol istemciden alınmaz.
    /// </summary>
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Fotograf(string? id, int sira, CancellationToken iptal)
    {
        var kayit = string.IsNullOrWhiteSpace(id) ? null : basvurular.BasvuruGetirByTakipNo(id.Trim());
        if (kayit is null || !ErisimKurallari.ErisebilirMi(User, kayit))
            return NotFound();
        if (sira < 0 || sira >= kayit.FotografYollari.Count)
            return NotFound();

        var yol = kayit.FotografYollari[sira];
        var akis = await dosyalar.AcAsync(yol, iptal);
        if (akis is null) return NotFound();

        Response.Headers.CacheControl = "private, no-store";
        return File(akis, IcerikTuru(yol));
    }

    // ===== Herkes: takip sorgusu =====

    [HttpGet]
    public IActionResult Sorgula(string? takipNo) =>
        View(new SorguSayfasi(new SorguFormu { TakipNo = takipNo?.Trim().ToUpperInvariant() ?? string.Empty }, null, null));

    // Telefon hanesi adres çubuğunda (URL) görünmesin diye sorgu POST ile yapılır.
    [HttpPost]
    [EnableRateLimiting(IstekSinirlari.Sorgu)]
    public async Task<IActionResult> Sorgula(SorguFormu form, CancellationToken iptal)
    {
        if (!ModelState.IsValid)
            return View(new SorguSayfasi(form, null, null));

        var kayit = basvurular.BasvuruGetirByTakipNo(form.TakipNo.Trim());
        var eslesti = kayit?.Telefon is { Length: >= 4 } tel && tel[^4..] == form.TelefonSon4;

        // FR-21: Hangi alanın yanlış olduğu söylenmez; tek tip yanıt.
        if (!eslesti)
            return View(new SorguSayfasi(form, null, "Bilgiler eşleşmedi."));

        // FR-22: Zaman çizelgesi tarihleri gösterilir; personel notları girişsiz sorguda GÖSTERİLMEZ.
        var gecmis = await denetim.GecmisAsync(kayit!.TakipNo, iptal);
        return View(new SorguSayfasi(form, kayit, null, gecmis));
    }

    // ===== Birim personeli / yönetici: işlem paneli =====

    [HttpGet]
    [Authorize(Policy = Politikalar.PersonelEkrani)]
    public async Task<IActionResult> Personel(CancellationToken iptal)
    {
        var yonetici = User.IsInRole(Roller.Yonetici);
        var birim = ErisimKurallari.BirimiAl(User);
        var rol = yonetici ? KullaniciRolu.Yonetici : KullaniciRolu.BirimPersoneli;

        var kayitlar = basvurular.TumBasvurulariGetir()
            .Where(b => yonetici || (birim is not null && b.BirimId == birim))
            .OrderByDescending(b => b.OlusturmaTarihi)
            .ToList();

        var satirlar = new List<PersonelSatiri>(kayitlar.Count);
        foreach (var b in kayitlar)
            satirlar.Add(new PersonelSatiri(b, SonrakiDurumlar(b, rol), await denetim.GecmisAsync(b.TakipNo, iptal)));

        var birimAdi = yonetici ? "Tüm birimler (Yönetici)" : db.Birimler.FirstOrDefault(x => x.Id == birim)?.Ad ?? "Birim yok";
        return View(new PersonelPaneli(birimAdi, satirlar));
    }

    [HttpPost]
    [Authorize(Policy = Politikalar.PersonelEkrani)]
    public async Task<IActionResult> Guncelle(DurumFormu form, CancellationToken iptal)
    {
        await using var tx = await db.Database.BeginTransactionAsync(iptal);
        if (await db.Basvurular.FindAsync(form.BasvuruId) is null) return NotFound();
        var kayit = basvurular.BasvuruGetirById(form.BasvuruId);
        if (kayit is null) return NotFound();

        // H3-K1: Personel yalnız KENDİ birimine atanmış başvuruyu güncelleyebilir. Başkasınınki → 403.
        // Birimi olmayan personel + birimi olmayan kayıt (null == null) da reddedilir.
        var yonetici = User.IsInRole(Roller.Yonetici);
        var birim = ErisimKurallari.BirimiAl(User);
        if (!yonetici && (birim is null || kayit.BirimId != birim))
            return Forbid();

        if (!ModelState.IsValid)
        {
            TempData["PersonelHata"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(h => h.ErrorMessage));
            return RedirectToAction(nameof(Personel));
        }

        // İşlemi yapan rol FORMDAN değil OTURUMDAN alınır.
        var eskiDurum = kayit.Durum;
        var gerekce = form.Not.Trim();
        var sonuc = basvurular.BasvuruDurumGuncelle(new DurumGuncelleDto
        {
            BasvuruId = kayit.Id,
            HedefDurum = form.HedefDurum, HedefBirimId = form.HedefBirimId,
            IslemYapanRol = yonetici ? KullaniciRolu.Yonetici : KullaniciRolu.BirimPersoneli,
            Gerekce = gerekce,
            // H3-K4 (#38): personelin gördüğü durum; bu arada değiştiyse servis reddeder.
            BeklenenDurum = form.GorulenDurum
        });

        if (sonuc.Basarili)
        {
            var hedef = form.HedefDurum == BasvuruDurumu.Atandi ? form.HedefBirimId : kayit.BirimId;
            await denetim.KaydetAsync(kayit.TakipNo, kullanicilar.GetUserId(User)!, eskiDurum,
                new BasvuruDurumIzi(form.HedefDurum, hedef, gerekce, yonetici ? Roller.Yonetici : Roller.BirimPersoneli),
                Ip(), iptal);
            await Tamamla(kayit, form.HedefDurum, hedef);
        }

        TempData[sonuc.Basarili ? "PersonelMesaj" : "PersonelHata"] = sonuc.Basarili
            ? $"{kayit.TakipNo}: durum \"{DurumGorunumu.Ad(form.HedefDurum)}\" olarak güncellendi."
            : sonuc.Mesaj;
        return RedirectToAction(nameof(Personel));
    }

    // ===== Yardımcılar =====

    [HttpPost, Authorize(Policy = Politikalar.Vatandas)]
    public async Task<IActionResult> Karar(int id, bool kabul, string? gerekce)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var kayit = basvurular.BasvuruGetirById(id);
        var sahip = kullanicilar.GetUserId(User)!;
        if (kayit == null || kayit.KullaniciId != sahip) return NotFound();
        var hedef = kabul ? BasvuruDurumu.Kapatildi : BasvuruDurumu.Islemde;
        var not = kabul ? "Çözüm onaylandı." : gerekce?.Trim();
        if (not?.Length > 1000) return BadRequest();
        var sonuc = basvurular.BasvuruDurumGuncelle(new DurumGuncelleDto
        {
            BasvuruId = id, BeklenenDurum = BasvuruDurumu.Cozuldu, HedefDurum = hedef,
            IslemYapanRol = KullaniciRolu.Vatandas, Gerekce = not
        });
        if (sonuc.Basarili)
        {
            await denetim.KaydetAsync(kayit.TakipNo, sahip, kayit.Durum,
                new BasvuruDurumIzi(hedef, kayit.BirimId, not, Roller.Vatandas), Ip());
            await Tamamla(kayit, hedef, kayit.BirimId);
        }
        TempData["Karar"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id = kayit.TakipNo });
    }

    private async Task Tamamla(BasvuruDetayDto b, BasvuruDurumu durum, int? birim)
    {
        if (birim.HasValue) IsKuyrugu.Dagit(db, birim.Value);
        if (b.KullaniciId != null && db.Users.Any(u => u.Id == b.KullaniciId))
            db.Bildirimler.Add(new Bildirim { BasvuruId = b.Id, KullaniciId = b.KullaniciId,
                Mesaj = $"{b.TakipNo} · {DurumGorunumu.Ad(durum)}" });
        await db.SaveChangesAsync();
        await db.Database.CommitTransactionAsync();
        try
        {
            if (b.KullaniciId != null) await hub.Clients.User(b.KullaniciId).SendAsync("Yenile");
            if (birim.HasValue) await hub.Clients.Group($"birim-{birim}").SendAsync("IsDegisti");
        }
        catch (Exception ex) { logger.LogWarning(ex, "Canlı uyarı gönderilemedi."); }
    }

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>
    /// Haritadan gelen nokta. İkisi de boşsa null (mahalle merkezi kullanılır). Biri boş, sayı değil ya da
    /// Batman sınır kutusu dışındaysa model hatası. Sayılar her zaman "." ondalıkla (InvariantCulture) okunur.
    /// </summary>
    private (double Enlem, double Boylam)? KonumuOku(BasvuruFormu form)
    {
        if (string.IsNullOrWhiteSpace(form.Enlem) && string.IsNullOrWhiteSpace(form.Boylam))
            return null;

        const NumberStyles Bicim = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        if (double.TryParse(form.Enlem, Bicim, CultureInfo.InvariantCulture, out var enlem)
            && double.TryParse(form.Boylam, Bicim, CultureInfo.InvariantCulture, out var boylam)
            && PortalSecenekleri.BatmanIcindeMi(enlem, boylam))
        {
            return (enlem, boylam);
        }

        ModelState.AddModelError(nameof(form.Enlem), "Haritada Batman il sınırları içinde bir nokta seçiniz.");
        return null;
    }

    /// <summary>
    /// Bu rolün bu kayıtta seçebileceği sonraki durumlar: servisin kullandığı GecisiDogrula ile süzülür,
    /// böylece ekranda yalnız sunucunun kabul edeceği seçenekler çıkar. Gerekçe zorunluluğu formda (Not) karşılanır.
    /// "Atandı" (başka birime yönlendirme) birim seçimi ister; H3-K3 #34'te eklenecek.
    /// </summary>
    private static IReadOnlyList<BasvuruDurumu> SonrakiDurumlar(BasvuruDetayDto kayit, KullaniciRolu rol) =>
        Enum.GetValues<BasvuruDurumu>()
            .Where(d => BasvuruGecisKurallari.GecisiDogrula(kayit.Durum, kayit.BirimId, new DurumGuncelleDto
                {
                    BasvuruId = kayit.Id,
                    HedefDurum = d, HedefBirimId = kayit.BirimId == 1 ? 2 : 1,
                    IslemYapanRol = rol,
                    Gerekce = "-"
                }).Basarili)
            .ToList();

    private static string IcerikTuru(string dosyaAdi) => Path.GetExtension(dosyaAdi).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => "image/jpeg"
    };

    /// <summary>Uzantı + dosya imzası (magic byte) kontrolü (FR-13).</summary>
    private static async Task<bool> FotografMiAsync(IFormFile dosya, CancellationToken iptal)
    {
        var baslik = new byte[12];
        await using var akis = dosya.OpenReadStream();
        var okunan = await akis.ReadAtLeastAsync(baslik, 12, throwOnEndOfStream: false, iptal);
        if (okunan < 12) return false;

        return Path.GetExtension(dosya.FileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => baslik[0] == 0xFF && baslik[1] == 0xD8 && baslik[2] == 0xFF,
            ".png" => baslik.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".webp" => baslik.AsSpan(0, 4).SequenceEqual("RIFF"u8) && baslik.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
    }
}
