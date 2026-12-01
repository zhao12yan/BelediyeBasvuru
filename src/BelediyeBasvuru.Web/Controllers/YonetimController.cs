
using BelediyeBasvuru.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BelediyeBasvuru.Web.Controllers;

[Authorize(Roles = "Admin")]
public class YonetimController : Controller
{
    private readonly IIstatistikServisi _istatistikServisi;

    public YonetimController(IIstatistikServisi istatistikServisi)
    {
        _istatistikServisi = istatistikServisi;
    }

    public async Task<IActionResult> Index()
    {
        var ozet = await _istatistikServisi.OzetGetirAsync();

        return View(ozet);
    }
}
