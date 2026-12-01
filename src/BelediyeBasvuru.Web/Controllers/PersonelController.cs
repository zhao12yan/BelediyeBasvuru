
using BelediyeBasvuru.Core.Entities;
using BelediyeBasvuru.Infrastructure.Data;
using BelediyeBasvuru.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BelediyeBasvuru.Web.Controllers;

[Authorize(Roles = "Admin")]
public class PersonelController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<Kullanici> _userManager;

    public PersonelController(
        AppDbContext context,
        UserManager<Kullanici> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var personeller = await _userManager.GetUsersInRoleAsync("Personel");

        var birimler = await _context.Birimler
            .AsNoTracking()
            .ToDictionaryAsync(b => b.Id, b => b.Ad);

        var liste = personeller.Select(p => new PersonelOlusturViewModel
        {
            Id = p.Id,
            AdSoyad = p.AdSoyad,
            Email = p.Email ?? "",
            Telefon = p.PhoneNumber ?? "",
            BirimId = p.BirimId,
            BirimAdi = p.BirimId.HasValue &&
                       birimler.ContainsKey(p.BirimId.Value)
                ? birimler[p.BirimId.Value]
                : "Atanmamış",
            AktifMi = p.AktifMi
        }).ToList();

        return View(liste);
    }

    [HttpGet]
    public async Task<IActionResult> Olustur()
    {
        await BirimleriYukle();
        return View(new PersonelOlusturViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(PersonelOlusturViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await BirimleriYukle();
            return View(model);
        }

        var birim = await _context.Birimler
            .FirstOrDefaultAsync(b => b.Id == model.BirimId && b.AktifMi);

        if (birim == null)
        {
            ModelState.AddModelError(nameof(model.BirimId), "Geçerli bir birim seçin.");
            await BirimleriYukle();
            return View(model);
        }

        var personel = new Kullanici
        {
            UserName = model.Email,
            Email = model.Email,
            AdSoyad = model.AdSoyad,
            PhoneNumber = model.Telefon,
            BirimId = model.BirimId,
            AktifMi = true,
            EmailConfirmed = true
        };

        var sonuc = await _userManager.CreateAsync(personel, model.Sifre);

        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError("", hata.Description);

            await BirimleriYukle();
            return View(model);
        }

        var rolSonuc = await _userManager.AddToRoleAsync(personel, "Personel");

        if (!rolSonuc.Succeeded)
        {
            await _userManager.DeleteAsync(personel);

            foreach (var hata in rolSonuc.Errors)
                ModelState.AddModelError("", hata.Description);

            await BirimleriYukle();
            return View(model);
        }

        TempData["Basari"] = "Personel başarıyla oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        var personel = await _userManager.FindByIdAsync(id);

        if (personel == null ||
            !await _userManager.IsInRoleAsync(personel, "Personel"))
            return NotFound();

        var model = new PersonelOlusturViewModel
        {
            Id = personel.Id,
            AdSoyad = personel.AdSoyad,
            Email = personel.Email ?? "",
            Telefon = personel.PhoneNumber ?? "",
            BirimId = personel.BirimId,
            AktifMi = personel.AktifMi
        };

        await BirimleriYukle();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(PersonelOlusturViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Id))
            return NotFound();

        ModelState.Remove(nameof(model.Sifre));

        if (!ModelState.IsValid)
        {
            await BirimleriYukle();
            return View(model);
        }

        var personel = await _userManager.FindByIdAsync(model.Id);

        if (personel == null ||
            !await _userManager.IsInRoleAsync(personel, "Personel"))
            return NotFound();

        var birim = await _context.Birimler
            .FirstOrDefaultAsync(b => b.Id == model.BirimId && b.AktifMi);

        if (birim == null)
        {
            ModelState.AddModelError(nameof(model.BirimId), "Geçerli bir birim seçin.");
            await BirimleriYukle();
            return View(model);
        }

        personel.AdSoyad = model.AdSoyad;
        personel.Email = model.Email;
        personel.UserName = model.Email;
        personel.PhoneNumber = model.Telefon;
        personel.BirimId = model.BirimId;
        personel.AktifMi = model.AktifMi;

        var sonuc = await _userManager.UpdateAsync(personel);

        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError("", hata.Description);

            await BirimleriYukle();
            return View(model);
        }

        TempData["Basari"] = "Personel bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumDegistir(string id)
    {
        var personel = await _userManager.FindByIdAsync(id);

        if (personel == null ||
            !await _userManager.IsInRoleAsync(personel, "Personel"))
            return NotFound();

        personel.AktifMi = !personel.AktifMi;

        var sonuc = await _userManager.UpdateAsync(personel);

        if (!sonuc.Succeeded)
        {
            TempData["Hata"] = "Personel durumu güncellenemedi.";
        }
        else
        {
            TempData["Basari"] = personel.AktifMi
                ? "Personel aktifleştirildi."
                : "Personel pasife alındı.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task BirimleriYukle()
    {
        ViewBag.Birimler = await _context.Birimler
            .Where(b => b.AktifMi)
            .OrderBy(b => b.Ad)
            .ToListAsync();
    }
}
