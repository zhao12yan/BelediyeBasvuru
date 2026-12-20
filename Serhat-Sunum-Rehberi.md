# Serhat Nas (Kişi 5) — 21 Aralık Final Sunumu Çalışma Rehberi

> [!TIP]
> **Canlı Demo Adresi:** `http://127.0.0.1:5212`
> **Hesaplar:** `yonetici@ornek.test` · `personel@ornek.test` · `vatandas@ornek.test`
> **Demo Parolası:** `Bb9!7dd94b5bde` *(örnek telefon son 4 hane: `1234`)*

---

## 1. Canlı Demo Akışı (5 Adım)
1. `yonetici@ornek.test` ile giriş yapıp **`/Yonetim`** panelini aç (G1–G5 kart/grafikleri + G6–G9 tablosu).
2. **`/Kurum/Panel`** üzerinden yeni bir **Duyuru** yayımla → **`/Kurum/Duyurular`** sayfasında vatandaş gözüyle doğrula.
3. **`/Kurum/Panel`** içinde bir **Kategori** açıp **Hedef gün (SLA)** alanını göster (örn. Temizlik 2 gün, Fen İşleri 10 gün).
4. Bir başvuruya itiraz edildikten sonra `/Yonetim` sayfasını yenileyip **Yeniden açılma oranını (G9)** açıkla.
5. **185+ otomatik xUnit test çıktısıyla** sunumu kapat.

---

## 2. G1–G9 Gösterge Sözlüğü (`docs/analiz/gostergeler.md`)

| Kod | Gösterge | Kısa Tanım | Dosya |
|---|---|---|---|
| **G1** | Açık Başvuru | `Yeni`, `Atandi`, `Islemde` olanların sayısı (`Cozuldu`, `Kapatildi`, `Reddedildi` hariç) | [IstatistikServisi.cs](file:///C:/Users/Serhat/.gemini/antigravity/scratch/BelediyeBasvuru/src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs) |
| **G2** | Bugünkü Yeni Başvuru | Türkiye saatine (UTC+3) göre bugün açılan başvurular | [IstatistikServisi.cs](file:///C:/Users/Serhat/.gemini/antigravity/scratch/BelediyeBasvuru/src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs) |
| **G3** | Durum Dağılımı | Tüm 6 enum durumunun adedi (0 dahil) — **Halka (`doughnut`) grafik** | [IstatistikServisi.cs](file:///C:/Users/Serhat/.gemini/antigravity/scratch/BelediyeBasvuru/src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs) |
| **G4** | Kategori Dağılımı | Her kategorideki başvuru adedi — **Sütun (`bar`) grafik** | [IstatistikServisi.cs](file:///C:/Users/Serhat/.gemini/antigravity/scratch/BelediyeBasvuru/src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs) |
| **G5** | Haftalık Trend | Son 7 gün (eskiden yeniye, Türkiye gününe göre) — **Çizgi (`line`) grafik** | [IstatistikServisi.cs](file:///C:/Users/Serhat/.gemini/antigravity/scratch/BelediyeBasvuru/src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs) |
| **G6** | Ortalama Çözüm Süresi | Yalnızca **şu an `Cozuldu`** olanlarda `Son Çözüm Zamanı − Açılış` (gün) | [IleriIstatistik.cs](file:///C:/Users/Serhat/.gemini/antigravity/scratch/BelediyeBasvuru/src/BelediyeBasvuru.Infrastructure/Services/IleriIstatistik.cs) |
| **G7** | SLA / Hedef Süre Aşımı | Hedef günü **kesin olarak aşan (`>`)** açık başvuruların tüm açık başvurulara % oranı | [IleriIstatistik.cs](file:///C:/Users/Serhat/.gemini/antigravity/scratch/BelediyeBasvuru/src/BelediyeBasvuru.Infrastructure/Services/IleriIstatistik.cs) |
| **G8** | Birim Performansı | Her birim için açık sayısı, çözülen sayısı ve ortalama çözüm günü tablosu | [IleriIstatistik.cs](file:///C:/Users/Serhat/.gemini/antigravity/scratch/BelediyeBasvuru/src/BelediyeBasvuru.Infrastructure/Services/IleriIstatistik.cs) |
| **G9** | Yeniden Açılma Oranı | `Cozuldu → Islemde` geçişi yapan **benzersiz** başvuruların, daha önce çözülmüş başvurulara % oranı | [IleriIstatistik.cs](file:///C:/Users/Serhat/.gemini/antigravity/scratch/BelediyeBasvuru/src/BelediyeBasvuru.Infrastructure/Services/IleriIstatistik.cs) |

---

## 3. Hızlı Kavram Sözlüğü (Serhat'ın Soruları)
- **LINQ nedir?** C# içinde uzun `foreach` döngüleri yazmadan, listeler ve veritabanı üzerinde tek satırda sayma (`Count`), filtreleme (`Where`), sıralama (`OrderBy`) ve dönüştürme (`Select`) yapmamızı sağlayan sorgulama yapısıdır.
- **`.Count(...)` nedir?** LINQ metodu. Parantez içindeki şartı sağlayan kaç kayıt varsa sayar (`int` döndürür).
- **EF Core nedir?** .NET'in **ORM** (*Object-Relational Mapper*) kütüphanesi. Elle SQL yazmak yerine veritabanıyla C# sınıfları ve LINQ üzerinden çalışmamızı sağlar; arka planda SQL Injection'a karşı güvenli parametreli SQL üretir.
- **`.AsNoTracking()` nedir?** EF Core normalde okuduğu her kaydı güncellenebilir diye bellekte takip eder. Sadece okuma yapılan sorgularda `.AsNoTracking()` bu takibi kapatır; RAM/CPU tasarrufu sağlar ve sorguyu hızlandırır.
- **`[Authorize(Policy = Politikalar.Yonetici)]` nasıl çalışır?** `KimlikKurulumu.cs` içinde `RequireRole(Roller.Yonetici)` tanımlıdır. ASP.NET Core kullanıcının şifreli `HttpOnly` kimlik çerezine bakar: girişsizse `/Hesap/Giris`, yanlış roldeyse `/Hesap/ErisimEngellendi` (**403 Forbidden**) sayfasına yönlendirir.
- **`DenetimKaydi` neden JSON kullanıyor?** Aynı tabloda Başvuru, Birim, Kategori, Duyuru ve HesapYetkisi işlemleri tutuluyor. Her birinin alanları farklı olduğu için tek kolonda JSON olarak düzenli saklıyoruz; hem okunabiliyor hem `Deserialize` ile tekrar C# nesnesine çevrilebiliyor.
- **`[Fact]` vs `[Theory]` nedir?** `[Fact]` parametresiz tek test senaryosudur; `[Theory]` ise `[InlineData]` veya `[MemberData]` ile aynı testi birden fazla veri satırıyla tekrar tekrar çalıştırır.

---

## 4. Dosya Bazlı "Hoca Ne Sorar?" (Kısa & Akılda Kalıcı Cevaplar)

### A) `IstatistikServisi.cs` & `Views/Yonetim/Index.cshtml` (G1–G5 ve Grafikler)
1. **Bu grafikleri nasıl çizdin, verileri nereden aldın?**
   - **Hesapla → Taşı → Çiz:** `IstatistikServisi` gerçek başvuruları çekip LINQ ile G1–G5'i hesaplıyor, `YonetimController` bunu `Index.cshtml` sayfasına gönderiyor, sayfa da JSON'a çevirip **Chart.js** (`<script src="~/lib/portal/chart.js"></script>`) ile `<canvas>` içine çiziyor.
2. **Neden `JsonSerializer.Serialize` ve `@Html.Raw` kullandın?**
   - Veri sunucuda (C#), grafik tarayıcıda (JavaScript). JS doğrudan C# listesini okuyamadığı için `JsonSerializer.Serialize` ile JSON dizisine çevirdik; `@Html.Raw` da Razor tırnakları `&quot;` yapmasın diye ham yazdı.
3. **Grafiği hangi kodla çizdin, orada nesne neresi?**
   - `new Chart(...)` ile yeni bir grafik **nesnesi** oluşturuyoruz; `document.getElementById` ile `<canvas>` kutusunu bulup içine `type` (`doughnut` G3 halka / `bar` G4 sütun / `line` G5 çizgi) ve `data` (`labels`: isimler + `datasets`: sayılar) vererek çizdiriyoruz.
4. **Kodda `Count`, `Select` ve `b =>` ne işe yarıyor?**
   - `Count` şarta uyanları sayar, `Select` her elemandan yeni bir nesne üretir (`new DurumAdedi`, `new KategoriAdedi`). `b =>` lambda ifadesidir; `b` listedeki her bir başvuruyu tek tek temsil eder.
5. **`k.Ad.Split(" (")[0]` ne yapıyor?**
   - Kategori isminde parantez varsa `" ("` yerinden bölüp sadece ilk kısmı alır (grafik etiketi kısa ve temiz görünsün diye).
6. **`public sealed class IstatistikServisi(...) : IIstatistikServisi` — sınıf, arayüz, `sealed` nedir?**
   - `IstatistikServisi` sınıf, `: IIstatistikServisi` uyguladığı arayüz (interface). Arayüz sayesinde sahte servisten gerçek veritabanına geçerken panel kodu hiç değişmedi. `sealed` bu sınıftan kalıtım alınmasını engeller.
7. **G2 (Bugünkü) ve G5 (Son 7 Gün) için neden doğrudan `DateTime.UtcNow` kullanmadın?**
   - Veritabanında tarihler UTC tutuluyor. Türkiye UTC+3 olduğu için gece 00:00–03:00 arasında gün kayması olmasın diye `TurkiyeGunu` fonksiyonuyla Türkiye saatine çevirip saydık.

### B) `IleriIstatistik.cs` (G6–G9 İleri Göstergeler)
1. **`record` ve `static class` neden kullandınız?**
   - `record` (`BirimOzeti`, `IleriOzet`) sadece veri taşımak için kısa sınıf tanımıdır. `IleriIstatistik` nesne durumu tutmadığı için `static class` yaptık; `new` demeden `IleriIstatistik.Hesapla(...)` diye çağrılır.
2. **Ortalama çözüm süresini (G6) nasıl buldunuz?**
   - Yalnızca **şu an `Cozuldu`** durumundaki kayıtlarda, `DenetimKaydi`'ndaki en son `Cozuldu` zamanı (`LastOrDefault`) ile `OlusturulmaTarihi` farkını gün cinsinden alıp `Average` ile ortalamasını bulduk. G8 aynı hesabı birime göre gruplar.
3. **Süre aşımı (G7) nasıl hesaplanır? Tam eşik gününde ne olur?**
   - Açık kayıtlarda `(simdi - OlusturulmaTarihi).TotalDays > HedefGun` koşulunda **kesin büyüktür (`>`)** kullanılır. 10 günlük hedefte tam 10. günde aşım `%0`, 1 saniye sonra `%100` olur.
4. **İki itiraz yeniden açılma oranını (G9) iki kez artırır mı?**
   - **Hayır.** `iz.Zip(iz.Skip(1)).Any(...)` ile ardışık hareketlerde en az bir kez `Cozuldu → Islemde` geçişi yapan **benzersiz** başvuruları sayarız. Payda daha önce çözülmüş başvurulardır; payda `0` ise sonuç `0` döner.

### C) `YonetimController.cs` & `KurumController.cs` (Yönetim ve Pasifleştirme)
1. **Pasif birim eski kayıtları siler mi?**
   - **Hayır**, silme yerine **pasifleştirme** (`AktifMi = false`) kullanılır. Aktif kategori, aktif personel veya kapanmamış/reddedilmemiş başvuru varsa birim kapatılamaz; pasif kategori yeni formda çıkmaz.
2. **Neden `BeginTransactionAsync(IsolationLevel.Serializable)` kullandınız?**
   - Kayıt ekleme/güncelleme ile `DenetimKaydi` yazma işlemi ikisi birden ya tam gerçekleşsin ya hiç gerçekleşmesin ve eşzamanlı yönetici çakışması olmasın diye.

### D) `BasvuruDenetimi.cs` (Denetim İzi)
1. **Kim hangi işlemi yaptı nasıl takip ediliyor?**
   - `KaydetAsync` her değişiklikte zaman (UTC), aktör (`YapanId`), hedef (`Basvuru:TakipNo`), IP adresi, `EskiDeger` ve `YeniDeger` (JSON) kaydeder. Panel son 100 işlemde kullanıcı kimliklerini ilk 6 karakterle kısaltır.
2. **Neden `JsonStringEnumConverter` kullandınız?**
   - Durumlar veritabanında anlamsız sayı (`0, 1, 2`) yerine okunabilir metin (`"Atandi"`, `"Cozuldu"`) olarak saklansın diye.

### E) `GuvenlikTestleri.cs` & `IleriTestleri.cs` (Test ve Güvenlik Kanıtı)
1. **Yetkisiz işlemleri nasıl sınadınız?**
   - xUnit ile 4 katmanı otomatik test ettik: (1) Yetki matrisi ve `KayitErisimi` policy (başka birim/vatandaş reddi), (2) Jetonsuz POST → `400 BadRequest` (CSRF), (3) Güvenlik başlıkları (`nosniff`, `DENY`, `CSP`, `Referrer-Policy`), (4) Hız sınırı aşımı → `429 TooManyRequests` + `Retry-After` (GET etkilenmez).
2. **Boş veri ve tam eşik gününde ne olur?**
   - `IleriTestleri.BosVeriVeHedefSiniri` boş tabloda `0` bekler; 10 günlük hedefte tam 10. günde `%0`, 10 gün + 1 saniyede `%100` aşım olduğunu otomatik doğrular. Gerçek kullanıcı memnuniyeti (SUS) ayrıca ölçülür.
