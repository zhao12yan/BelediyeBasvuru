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

public class KurumController(AppDbContext db) : Controller
{
    public IActionResult Index() => View();
    public IActionResult Duyurular(int? id)
    {
        var liste = db.Duyurular.Where(x => x.Yayinda && (id == null || x.Id == id))
            .OrderByDescending(x => x.TarihUtc).ToList();
        if (id.HasValue && liste.Count == 0) return NotFound();
        return View(liste);
    }

    [Authorize(Policy = Politikalar.Yonetici)]
    public IActionResult Panel() => View();

    [HttpPost, Authorize(Policy = Politikalar.Yonetici)]
    public async Task<IActionResult> Kaydet(string tur, int id, string ad, bool aktif,
        string? metin, int birimId, int gun)
    {
        IActionResult Bitir(string mesaj)
        {
            TempData["Sonuc"] = mesaj;
            return RedirectToAction(nameof(Panel));
        }
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(ad) || ad.Length > 100 || metin?.Length > 4000)
            return Bitir("Ad ve alan uzunluklarını kontrol edin.");
        ad = ad.Trim();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        object kayit;
        string eski;
        switch (tur)
        {
            case "Birim":
                var b = id == 0 ? new Birim() : db.Birimler.Find(id);
                if (b == null) return NotFound();
                if (db.Birimler.Any(x => x.Ad == ad && x.Id != id)) return Bitir("Birim zaten var.");
                if (!aktif && id != 0 && (db.Hizmetler.Any(x => x.BirimId == id && x.AktifMi)
                    || db.Users.Any(x => x.BirimId == id && !x.PasifMi)
                    || db.Basvurular.Any(x => x.BirimId == id && x.Durum != "Kapatildi" && x.Durum != "Reddedildi")))
                    return Bitir("Önce bağlı kategori, personel ve başvuruları taşıyın.");
                kayit = b;
                eski = JsonSerializer.Serialize(new { b.Ad, b.AktifMi });
                b.Ad = ad;
                b.AktifMi = aktif;
                break;
            case "Kategori":
                var k = id == 0 ? new Hizmet() : db.Hizmetler.Find(id);
                if (k == null) return NotFound();
                if (gun is < 1 or > 365 || !db.Birimler.Any(x => x.Id == birimId && x.AktifMi)
                    || db.Hizmetler.Any(x => x.Ad == ad && x.Id != id))
                    return Bitir("Benzersiz kategori adı, aktif birim ve 1–365 gün seçin.");
                kayit = k;
                eski = JsonSerializer.Serialize(new { k.Ad, k.AktifMi, k.BirimId, k.HedefGun });
                k.Ad = ad;
                k.BirimId = birimId;
                k.HedefGun = gun;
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
                d.Yayinda = aktif;
                d.TarihUtc = DateTime.UtcNow;
                break;
            default: return BadRequest();
        }
        if (id == 0) db.Add(kayit);
        await db.SaveChangesAsync();
        db.Set<DenetimKaydi>().Add(new()
        {
            Islem = tur, HedefId = $"{tur}:{db.Entry(kayit).Property("Id").CurrentValue}",
            ZamanUtc = DateTime.UtcNow, YapanId = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
            Ip = HttpContext.Connection.RemoteIpAddress?.ToString(), EskiDeger = id == 0 ? "{}" : eski,
            YeniDeger = JsonSerializer.Serialize(db.Entry(kayit).Properties.ToDictionary(p => p.Metadata.Name, p => p.CurrentValue))
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Bitir($"{tur} kaydedildi.");
    }
}
