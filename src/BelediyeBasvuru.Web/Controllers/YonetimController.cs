using BelediyeBasvuru.Core.Interfaces;
using BelediyeBasvuru.Core.Yetki;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BelediyeBasvuru.Web.Controllers;

// YETKİ ÖZNİTELİĞİ (Attribute): Bu controller'a sadece "Yonetici" rolündeki kullanıcılar girebilir.
// Vatandaş veya personel /Yonetim adresine girmeye çalışırsa erişim reddedilir (403 Forbidden / Giriş yönlendirmesi).
[Authorize(Policy = Politikalar.Yonetici)]
// SINIF (class): ": Controller" = ASP.NET Core MVC'nin Controller sınıfından kalıtım (miras) alır.
public class YonetimController : Controller
{
    // ALAN (field): İstatistik servisini tutar; readonly = sadece kurucuda (constructor) atanır, sonra değişmez.
    private readonly IIstatistikServisi _istatistikServisi;

    // KURUCU METOT (Constructor): Dependency Injection ile dışarıdan IIstatistikServisi nesnesi gelir.
    public YonetimController(IIstatistikServisi istatistikServisi)
    {
        _istatistikServisi = istatistikServisi;
    }

    // ACTION METODU (fonksiyon): Tarayıcı "/Yonetim" veya "/Yonetim/Index" isteği atınca bu çalışır.
    // [FromServices] AppDbContext db -> Veritabanı bağlamını (DbContext) DI üzerinden sadece bu metoda alır.
    public async Task<IActionResult> Index([FromServices] BelediyeBasvuru.Infrastructure.Data.AppDbContext db)
    {
        // G1–G5 (Açık, Bugünkü, Durum, Kategori, 7 Gün) verilerini asenkron (await) hesaplar.
        var ozet = await _istatistikServisi.OzetGetirAsync();

        // G6–G9 (Ortalama çözüm, Süre aşımı, Birim performansı, Yeniden açılma) verilerini ViewBag ile sayfaya taşır.
        ViewBag.Ileri = BelediyeBasvuru.Infrastructure.Services.IleriIstatistik.Hesapla(db, DateTime.UtcNow);

        // "ozet" nesnesini Views/Yonetim/Index.cshtml sayfasına @model olarak gönderir.
        return View(ozet);
    }
}
