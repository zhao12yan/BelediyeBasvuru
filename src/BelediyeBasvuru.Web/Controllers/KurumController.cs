using System.Security.Claims;
using System.Text.Json;
using BelediyeBasvuru.Core.Entities;
using BelediyeBasvuru.Core.Yetki;
using BelediyeBasvuru.Infrastructure.Data;
using BelediyeBasvuru.Infrastructure.Kimlik;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BelediyeBasvuru.Web.Controllers;

// SINIF (class): Birincil kurucu ile veritabanı (AppDbContext db) alır; MVC Controller'dan kalıtım alır.
public class KurumController(AppDbContext db) : Controller
{
    public IActionResult Index() => View();

    // VATANDAŞ EKRANI (/Kurum/Duyurular): Herkese açık; sadece Yayinda == true olan duyuruları yeniden eskiye listeler.
    public IActionResult Duyurular(int? id)
    {
        var liste = db.Duyurular.Where(x => x.Yayinda && (id == null || x.Id == id))
            .OrderByDescending(x => x.TarihUtc).ToList();
        if (id.HasValue && liste.Count == 0) return NotFound();
        return View(liste);
    }

    // YÖNETİM EKRANI (/Kurum/Panel): Sadece Yonetici rolü girebilir (Politikalar.Yonetici).
    [Authorize(Policy = Politikalar.Yonetici)]
    public IActionResult Panel() => View();

    // POST ACTION (/Kurum/Kaydet): Birim, Kategori veya Duyuru ekler/günceller. Sadece Yonetici POST atabilir.
    [HttpPost, Authorize(Policy = Politikalar.Yonetici)]
    public async Task<IActionResult> Kaydet(string tur, int id, string ad, bool aktif,
        string? metin, int birimId, int gun)
    {
        // YEREL FONKSİYON: TempData["Sonuc"] ile ekrana bilgi mesajı bırakıp Panel'e geri yönlendirir (PRG deseni).
        IActionResult Bitir(string mesaj)
        {
            TempData["Sonuc"] = mesaj;
            return RedirectToAction(nameof(Panel));
        }

        // GİRDİ DOĞRULAMA: Ad boş olamaz, max 100 karakter; duyuru metni max 4000 karakter.
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(ad) || ad.Length > 100 || metin?.Length > 4000)
            return Bitir("Ad ve alan uzunluklarını kontrol edin.");
        ad = ad.Trim();

        // TRANSACTION (Serializable): Kayıt + DenetimKaydi ikisi birden ya tam yazılır ya hiç yazılmaz; eşzamanlı çakışmayı önler.
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        object kayit;
        string eski;
        switch (tur)
        {
            case "Birim":
                var b = id == 0 ? new Birim() : db.Birimler.Find(id); // id==0 yeni nesne, değilse mevcut kayıt.
                if (b == null) return NotFound();
                if (db.Birimler.Any(x => x.Ad == ad && x.Id != id)) return Bitir("Birim zaten var.");
                // PASİFLEŞTİRME KORUMASI (Silme yok!): Bağlı aktif kategori, aktif personel veya açık başvuru varsa kapatılamaz!
                if (!aktif && id != 0 && (db.Hizmetler.Any(x => x.BirimId == id && x.AktifMi)
                    || db.Users.Any(x => x.BirimId == id && !x.PasifMi)
                    || db.Basvurular.Any(x => x.BirimId == id && x.Durum != "Kapatildi" && x.Durum != "Reddedildi")))
                    return Bitir("Önce bağlı kategori, personel ve başvuruları taşıyın.");
                kayit = b;
                eski = JsonSerializer.Serialize(new { b.Ad, b.AktifMi }); // Denetim izi için değişiklik öncesi JSON.
                b.Ad = ad;
                b.AktifMi = aktif;
                break;
            case "Kategori":
                var k = id == 0 ? new Hizmet() : db.Hizmetler.Find(id);
                if (k == null) return NotFound();
                // HEDEF GÜN (SLA) KURALI: 1–365 gün arası olmalı, bağlı birim aktif olmalı ve kategori adı benzersiz olmalı.
                if (gun is < 1 or > 365 || !db.Birimler.Any(x => x.Id == birimId && x.AktifMi)
                    || db.Hizmetler.Any(x => x.Ad == ad && x.Id != id))
                    return Bitir("Benzersiz kategori adı, aktif birim ve 1–365 gün seçin.");
                kayit = k;
                eski = JsonSerializer.Serialize(new { k.Ad, k.AktifMi, k.BirimId, k.HedefGun });
                k.Ad = ad;
                k.BirimId = birimId;
                k.HedefGun = gun; // G7 (Hedef Süre Aşımı) hesabında kullanılan SLA hedef günü!
                k.AktifMi = aktif;
                break;
            case "Duyuru":
                if (string.IsNullOrWhiteSpace(metin)) return Bitir("Duyuru metni gereklidir.");
                var d = id == 0 ? new Duyuru() : db.Duyurular.Find(id);
                if (d == null) return NotFound();
                kayit = d;
                eski = JsonSerializer.Serialize(d);
                d.Baslik = ad;
                d.Icerik = metin.Trim();
                d.Yayinda = aktif; // true yapılınca vatandaşın /Kurum/Duyurular ekranında anında görünür.
                d.TarihUtc = DateTime.UtcNow;
                break;
            default: return BadRequest();
        }
        if (id == 0) db.Add(kayit); // Yeni kayıtsa EF Core'a ekle.
        await db.SaveChangesAsync(); // 1. Kaydı veritabanına yaz (yeni kaydın Id'si burada oluşur).

        // DENETİM KAYDI (Audit Log): Kim, ne zaman, hangi IP'den, hangi kaydı, neyden neye değiştirdi?
        db.Set<DenetimKaydi>().Add(new()
        {
            Islem = tur, HedefId = $"{tur}:{db.Entry(kayit).Property("Id").CurrentValue}",
            ZamanUtc = DateTime.UtcNow, YapanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
            Ip = HttpContext.Connection.RemoteIpAddress?.ToString(), EskiDeger = id == 0 ? "{}" : eski,
            YeniDeger = JsonSerializer.Serialize(db.Entry(kayit).Properties.ToDictionary(p => p.Metadata.Name, p => p.CurrentValue))
        });
        await db.SaveChangesAsync(); // 2. Denetim kaydını yaz.
        await tx.CommitAsync();      // 3. İkisi de başarılıysa transaction'ı onayla.
        return Bitir($"{tur} kaydedildi.");
    }
}
