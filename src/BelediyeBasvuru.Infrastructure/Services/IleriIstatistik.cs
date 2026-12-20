using System.Text.Json;
using System.Text.Json.Serialization;
using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Core.Interfaces;
using BelediyeBasvuru.Infrastructure.Data;
using BelediyeBasvuru.Infrastructure.Kimlik;

namespace BelediyeBasvuru.Infrastructure.Services;

// RECORD (veri taşıyıcı kayıt sınıfları): Sadece veri tutmak için kısa sınıf tanımı.
// BirimOzeti: Tablodaki her bir birim satırı (Birim adı, açık sayısı, çözülen sayısı, ortalama gün).
public record BirimOzeti(string Ad, int Acik, int Cozulen, double Gun);
// IleriOzet: /Yonetim alt kısmındaki 3 kart (Gun, Asim, Itiraz) + birim tablosu listesi.
public record IleriOzet(double Gun, double Asim, double Itiraz, List<BirimOzeti> Birimler);

// STATIC SINIF (static class): Nesnesi (new ile) oluşturulmaz; içindeki Hesapla metodu doğrudan sınıf adıyla çağrılır.
public static class IleriIstatistik
{
    // METOT (fonksiyon): Veritabanından (db) ve şu anki zamandan (simdi) ileri istatistikleri hesaplayıp IleriOzet nesnesi döner.
    public static IleriOzet Hesapla(AppDbContext db, DateTime simdi)
    {
        // JSON ayar nesnesi: Enum değerlerini sayı (0,1,2) yerine metin ("Cozuldu") olarak okuyabilmek için.
        var json = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };

        // 1. DenetimKaydi tablosundan sadece başvuru durum değişikliklerini çekip, TakipNo'ya göre (HedefId) gruplar (ToLookup).
        var izler = db.Set<DenetimKaydi>().Where(x => x.Islem == BasvuruDenetimi.Islem)
            .OrderBy(x => x.Id).AsEnumerable()
            .Select(x => (x.HedefId, x.ZamanUtc, Durum: JsonSerializer.Deserialize<BasvuruDurumIzi>(x.YeniDeger, json)!.Durum))
            .ToLookup(x => x.HedefId);

        // 2. Her kategorinin (Hizmet) hedef gün sayısını sözlüğe (Dictionary: HizmetId -> HedefGun) alır.
        var hedef = db.Hizmetler.ToDictionary(x => x.Id, x => x.HedefGun);

        // 3. Tüm başvuruları tek tek gezip her biri için özet hesaplar (Select + lambda "b => { ... }").
        var veriler = db.Basvurular.AsEnumerable().Select(b =>
        {
            var iz = izler["Basvuru:" + b.TakipNo].ToArray(); // Bu başvurunun tarih sırasına göre tüm durum geçmişi.
            var son = iz.LastOrDefault(x => x.Durum == BasvuruDurumu.Cozuldu); // En son "Cozuldu" olduğu denetim kaydı.
            var cozuldu = son.ZamanUtc != default; // Daha önce en az bir kez çözülmüş mü?
            var acik = b.Durum is "Yeni" or "Atandi" or "Islemde"; // Şu an açık mı?

            // G9 (Yeniden Açılma Oranı): Zip(iz.Skip(1)) ardışık iki hareketi (önceki, sonraki) eşleştirir.
            // Any(...): "Cozuldu" ardından "Islemde" gelmişse (itiraz/yeniden açılma) true döner. 2 kez itiraz olsa da tek başvuru sayılır!
            var tekrar = iz.Zip(iz.Skip(1)).Any(p => p.First.Durum == BasvuruDurumu.Cozuldu &&
                p.Second.Durum == BasvuruDurumu.Islemde);

            // G6 (Ortalama Çözüm Süresi): Yalnızca ŞU AN "Cozuldu" durumundaki kayıtlarda (son çözüm zamanı - açılış tarihi) gün cinsinden.
            double? sure = cozuldu && b.Durum == "Cozuldu" ? (son.ZamanUtc - b.OlusturulmaTarihi).TotalDays : null;

            // Anonim nesne (new { ... }) ile hesaplanan değerleri döndürür.
            // G7 (SLA / Hedef Süre Aşımı): Açık ise ve geçen süre hedef günden KESİN OLARAK büyükse (>) süre aşımı sayılır (varsayılan hedef: 7 gün).
            return new { b.BirimId, acik, cozuldu, tekrar, sure,
                gec = acik && (simdi - b.OlusturulmaTarihi).TotalDays > hedef.GetValueOrDefault(b.HizmetId ?? 0, 7) };
        }).ToList();

        // YEREL FONKSİYON (local function): Yüzde oranı hesaplar; payda (toplam) 0 ise sıfıra bölme hatası olmaması için 0 döner.
        static double Oran(int sayi, int toplam) => toplam == 0 ? 0 : 100.0 * sayi / toplam;

        // 4. G8 (Birim Performansı): Her birim için açık, çözülen ve ortalama çözüm gününü hesaplar.
        var birimler = db.Birimler.AsEnumerable().Select(b =>
        {
            var grup = veriler.Where(x => x.BirimId == b.Id).ToList();
            return new BirimOzeti(b.Ad, grup.Count(x => x.acik), grup.Count(x => x.sure != null),
                grup.Average(x => x.sure) ?? 0); // Veri yoksa (null) "?? 0" ile 0 gösterir.
        }).ToList();

        // Sonuç nesnesi (IleriOzet): G6 (Ortalama Çözüm Günü), G7 (Süre Aşımı %), G9 (Yeniden Açılma %), G8 (Birim Performansı).
        return new(veriler.Average(x => x.sure) ?? 0,
            Oran(veriler.Count(x => x.gec), veriler.Count(x => x.acik)),
            Oran(veriler.Count(x => x.tekrar), veriler.Count(x => x.cozuldu)), birimler);
    }
}
