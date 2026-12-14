using BelediyeBasvuru.Infrastructure.Data;
using BelediyeBasvuru.Core.Yetki;

namespace BelediyeBasvuru.Infrastructure.Services;

public static class IsKuyrugu
{
    // Çağıran, durum veya rol değişimiyle aynı işlem içinde kaydeder.
    public static void Dagit(AppDbContext db, int birim)
    {
        var personel = (from k in db.Users
                        join ur in db.UserRoles on k.Id equals ur.UserId
                        join r in db.Roles on ur.RoleId equals r.Id
                        where !k.PasifMi && k.BirimId == birim && r.Name == Roller.BirimPersoneli
                        orderby k.Id
                        select k.Id).ToList();
        var isler = db.Basvurular.Where(b => b.BirimId == birim &&
            (b.Durum == "Atandi" || b.Durum == "Islemde"))
            .OrderBy(b => b.OlusturulmaTarihi).ThenBy(b => b.Id).ToList();
        var yuk = personel.ToDictionary(id => id, id => isler.Count(b => b.PersonelId == id));
        foreach (var istek in isler.Where(b => b.PersonelId == null || !yuk.ContainsKey(b.PersonelId)))
        {
            istek.PersonelId = personel.MinBy(id => yuk[id]);
            if (istek.PersonelId is string id) yuk[id]++;
        }
    }
}
