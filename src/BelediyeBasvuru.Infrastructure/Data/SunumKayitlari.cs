using BelediyeBasvuru.Core.Entities;
using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Core.Interfaces;
using BelediyeBasvuru.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BelediyeBasvuru.Infrastructure.Data;

internal static class SunumKayitlari
{
    public static async Task Ekle(AppDbContext db, UserManager<Kullanici> kimlik)
    {
        var sahip = await kimlik.FindByEmailAsync("vatandas@ornek.test");
        var personel = await kimlik.FindByEmailAsync("personel@ornek.test");
        if (sahip == null || personel == null) return;
        await using var tx = await db.Database.BeginTransactionAsync();
        if (!db.Duyurular.Any())
            db.Duyurular.Add(new Duyuru { Baslik = "Mahalle bakım talepleri", Yayinda = true,
                TarihUtc = DateTime.UtcNow, Icerik = "Kaldırım ve asfalt sorunları için Fen İşleri kategorisini seçin. Adresi mahalle ve sokak bilgisiyle açıklayın." });
        var denetim = new BasvuruDenetimi(db);
        foreach (var (id, konu, gun, cozuldu) in new[] {
            (1, "Kaldırım taşı değişimi", 2, true), (2, "Parkta kırık bank", 4, false),
            (3, "Konteyner talebi", 3, false), (4, "Su kaçağı", 1, false), (5, "Gürültü bildirimi", 5, false) })
        {
            var k = await db.Hizmetler.FindAsync(id);
            if (k == null || !k.AktifMi) continue;
            var b = new Basvuru
            {
                Baslik = konu, Telefon = "05550001234", AdSoyad = sahip.AdSoyad,
                Email = sahip.Email!, Aciklama = "Örnek kayıt. Mahallede inceleme rica ediyorum.",
                TakipNo = $"DEMO-{id}", KullaniciId = sahip.Id, HizmetId = k.Id, Kategori = k.Ad,
                BirimId = k.BirimId, MahalleId = 102, Konum = "Okul karşısı",
                Durum = cozuldu ? "Cozuldu" : "Atandi", OlusturulmaTarihi = DateTime.UtcNow.AddDays(-gun)
            };
            db.Basvurular.Add(b);
            await db.SaveChangesAsync();
            b.TakipNo = $"BLD-{b.OlusturulmaTarihi.Year}-{b.Id:D6}-{b.Id % 10}";
            await denetim.KaydetAsync(b.TakipNo, sahip.Id, null, new(BasvuruDurumu.Yeni, null, null, "Vatandas"), null);
            await denetim.KaydetAsync(b.TakipNo, "Sistem", BasvuruDurumu.Yeni,
                new(BasvuruDurumu.Atandi, k.BirimId, null, "Sistem"), null);
            if (cozuldu)
            {
                b.PersonelId = personel.Id;
                await denetim.KaydetAsync(b.TakipNo, personel.Id, BasvuruDurumu.Atandi,
                    new(BasvuruDurumu.Islemde, k.BirimId, "Ekip sahada.", "BirimPersoneli"), null);
                await denetim.KaydetAsync(b.TakipNo, personel.Id, BasvuruDurumu.Islemde,
                    new(BasvuruDurumu.Cozuldu, k.BirimId, "Taşlar yenilendi.", "BirimPersoneli"), null);
            }
            var izler = db.Set<Kimlik.DenetimKaydi>().Where(x => x.HedefId == "Basvuru:" + b.TakipNo).OrderBy(x => x.Id).ToList();
            for (var n = 0; n < izler.Count; n++)
                izler[n].ZamanUtc = b.OlusturulmaTarihi.AddHours(n == 3 ? 24 : n);
            db.Bildirimler.Add(new Bildirim { KullaniciId = sahip.Id, BasvuruId = b.Id,
                TarihUtc = izler.Last().ZamanUtc, Mesaj = b.TakipNo + (cozuldu ? " · Çözüldü" : " · Birime Atandı") });
            IsKuyrugu.Dagit(db, k.BirimId);
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
    }
}
