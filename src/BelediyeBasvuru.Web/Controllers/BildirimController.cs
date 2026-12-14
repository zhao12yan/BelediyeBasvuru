using System.Security.Claims;
using BelediyeBasvuru.Core.Yetki;
using BelediyeBasvuru.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace BelediyeBasvuru.Web.Controllers;

[Authorize]
public sealed class BildirimHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        if (Context.User is { } user && user.IsInRole(Roller.BirimPersoneli)
            && ErisimKurallari.BirimiAl(user) is int id)
            await Groups.AddToGroupAsync(Context.ConnectionId, $"birim-{id}");
        await base.OnConnectedAsync();
    }
}

[Authorize, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class BildirimController(AppDbContext db) : Controller
{
    private string Sahip => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public IActionResult Index() => View(db.Bildirimler.Include(x => x.Basvuru)
        .Where(x => x.KullaniciId == Sahip).OrderByDescending(x => x.Id).ToList());

    public IActionResult Sayi() => Json(db.Bildirimler.Count(x => x.KullaniciId == Sahip && !x.Okundu));

    [HttpPost]
    public async Task<IActionResult> Oku(int id)
    {
        var kayit = await db.Bildirimler.SingleOrDefaultAsync(x => x.Id == id && x.KullaniciId == Sahip);
        if (kayit == null) return NotFound();
        kayit.Okundu = true;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
