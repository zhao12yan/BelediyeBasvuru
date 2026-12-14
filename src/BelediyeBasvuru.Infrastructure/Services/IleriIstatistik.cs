using System.Text.Json;
using System.Text.Json.Serialization;
using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Core.Interfaces;
using BelediyeBasvuru.Infrastructure.Data;
using BelediyeBasvuru.Infrastructure.Kimlik;

namespace BelediyeBasvuru.Infrastructure.Services;

public record BirimOzeti(string Ad, int Acik, int Cozulen, double Gun);
public record IleriOzet(double Gun, double Asim, double Itiraz, List<BirimOzeti> Birimler);

public static class IleriIstatistik
{
    public static IleriOzet Hesapla(AppDbContext db, DateTime simdi)
    {
        var json = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        var izler = db.Set<DenetimKaydi>().Where(x => x.Islem == BasvuruDenetimi.Islem)
            .OrderBy(x => x.Id).AsEnumerable()
            .Select(x => (x.HedefId, x.ZamanUtc, Durum: JsonSerializer.Deserialize<BasvuruDurumIzi>(x.YeniDeger, json)!.Durum))
            .ToLookup(x => x.HedefId);
        var hedef = db.Hizmetler.ToDictionary(x => x.Id, x => x.HedefGun);
        var veriler = db.Basvurular.AsEnumerable().Select(b =>
        {
            var iz = izler["Basvuru:" + b.TakipNo].ToArray();
            var son = iz.LastOrDefault(x => x.Durum == BasvuruDurumu.Cozuldu);
            var cozuldu = son.ZamanUtc != default;
            var acik = b.Durum is "Yeni" or "Atandi" or "Islemde";
            var tekrar = iz.Zip(iz.Skip(1)).Any(p => p.First.Durum == BasvuruDurumu.Cozuldu &&
                p.Second.Durum == BasvuruDurumu.Islemde);
            double? sure = cozuldu && b.Durum == "Cozuldu" ? (son.ZamanUtc - b.OlusturulmaTarihi).TotalDays : null;
            return new { b.BirimId, acik, cozuldu, tekrar, sure,
                gec = acik && (simdi - b.OlusturulmaTarihi).TotalDays > hedef.GetValueOrDefault(b.HizmetId ?? 0, 7) };
        }).ToList();
        static double Oran(int sayi, int toplam) => toplam == 0 ? 0 : 100.0 * sayi / toplam;
        var birimler = db.Birimler.AsEnumerable().Select(b =>
        {
            var grup = veriler.Where(x => x.BirimId == b.Id).ToList();
            return new BirimOzeti(b.Ad, grup.Count(x => x.acik), grup.Count(x => x.sure != null),
                grup.Average(x => x.sure) ?? 0);
        }).ToList();
        return new(veriler.Average(x => x.sure) ?? 0,
            Oran(veriler.Count(x => x.gec), veriler.Count(x => x.acik)),
            Oran(veriler.Count(x => x.tekrar), veriler.Count(x => x.cozuldu)), birimler);
    }
}
