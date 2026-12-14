using BelediyeBasvuru.Core.Interfaces;
using BelediyeBasvuru.Core.Yetki;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BelediyeBasvuru.Web.Controllers;

[Authorize(Policy = Politikalar.Yonetici)]
public class YonetimController : Controller
{
    private readonly IIstatistikServisi _istatistikServisi;

    public YonetimController(IIstatistikServisi istatistikServisi)
    {
        _istatistikServisi = istatistikServisi;
    }

    public async Task<IActionResult> Index([FromServices] BelediyeBasvuru.Infrastructure.Data.AppDbContext db)
    {
        var ozet = await _istatistikServisi.OzetGetirAsync();

        ViewBag.Ileri = BelediyeBasvuru.Infrastructure.Services.IleriIstatistik.Hesapla(db, DateTime.UtcNow);
        return View(ozet);
    }
}
