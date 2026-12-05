# Soru-Cevap Provası (%60 sunumu, 7 Aralık)

Hocanın sorabileceği sorular, kısa cevaplar ve kodun yeri. Cevabı ezberlemeyin; dosyayı açıp **kendi
cümlenizle** anlatabilecek hâle gelin. Her kişi önce kendi bölümünü, sonra "Herkes" bölümünü çalışsın.

**Çalışma yöntemi:** İki kişi eşleşin. Biri soruyu okusun, diğeri dosyayı açıp cevaplasın (1 dakika).
Takıldığınız soruyu işaretleyin, ekipçe tekrar edin. Sunumdan önce `dotnet test` çalıştırıp sonucu görün.

---

## A. Herkes bilmeli

**A1. Proje ne yapıyor, tek cümle?**
Batman'da vatandaşın sorunları fotoğraf ve konumla bildirdiği, başvurunun otomatik ilgili müdürlüğe
atandığı, personelin işlediği ve vatandaşın takip ettiği bir web portalı.

**A2. Hangi teknolojiler?**
ASP.NET Core MVC (.NET 10), EF Core, SQL Server 2022, ASP.NET Core Identity, Razor + Bootstrap + JavaScript,
Leaflet, Chart.js, xUnit, Docker Compose, GitHub Actions.

**A3. Süreç modeliniz?**
Artımlı. Planlama ve çözümleme şelale gibi önce bitti (Kontrol 1). Gerçekleştirim iki artım: %60 temel akış
(Kontrol 2), %100 sağlamlaştırma (Kontrol 3). Gerekçe: her kontrolde çalışan sürüm, küçük ekip, gereksinimler
baştan belli. Belge: `docs/teslim/proje-raporu.md` §2.

**A4. Mimari nasıl?**
Üç katman / üç proje: Core (iş kuralları, bağımlılıksız) ← Infrastructure (EF Core, servisler) ← Web (MVC).
Bağımlılık hep içe doğru. Web servisleri arayüzle kullanır; hangi sınıfın verileceği
`src/BelediyeBasvuru.Infrastructure/DependencyInjection.cs`'te.

**A5. Dependency Injection nedir, nerede?**
Bir sınıf ihtiyaç duyduğu servisi kendisi `new` ile oluşturmaz, kurucusunda (constructor) ister; ASP.NET
verir. Kayıtlar `DependencyInjection.cs:34-49` ve `Program.cs:15-22`. Örnek: `BasvuruController` kurucusu
`IBasvuruService` ister (`BasvuruController.cs:28-33`). Faydası: testte Mock, uygulamada gerçek servis.

**A6. Scoped / Singleton / Transient farkı?**
Scoped: her HTTP isteğine bir nesne (DbContext ve onu kullanan servisler Scoped). Singleton: uygulama
boyunca tek nesne (`KayitErisimIsleyicisi`). Transient: her istendiğinde yeni.

**A7. Bir başvuru oluşturulunca arkada ne oluyor?**
Rapor §5.2'deki 16 adım. Kısaca: CSRF → istek sınırı → Vatandaş yetkisi → form doğrulama → konum ve foto
kontrolü → çift gönderim kontrolü → fotolar web kökü dışına → `BasvuruService.BasvuruOlustur` (servis
doğrulaması + transaction + takip no) → denetim "Yeni" → Sistem rolüyle "Atandı" → denetim → takip no ekranı.
Kod: `BasvuruController.cs:56`.

**A8. Durumlar ve geçişler?**
Yeni → Atandı → İşlemde → Çözüldü → Kapatıldı; ret ve itiraz yolları var. Tek yerde:
`Core/Enums/BasvuruGecisKurallari.cs:11-31`. Rol/gerekçe kuralları `GecisiDogrula` satır 42.

**A9. Kaç test var, nasıl çalıştırılır?**
178, hepsi geçiyor (gerçek SQL Server dahil). `dotnet test`. Bağlantı yoksa SQL testleri atlanır; CI'da SQL
Server konteyneriyle zorunlu.

**A10. Projeyi nasıl kurarım?**
`docker compose up --build` → `http://localhost:8080`. Veya Windows'ta `dotnet run --project src/BelediyeBasvuru.Web` (LocalDB).

**A11. %60'ta ne eksik?**
SignalR bildirim, personel ekranında başka birime yönlendirme seçeneği, iş yüküne göre personel atama,
telefon maskeleme, foto yeniden kodlama, G6–G9, gerçek kullanıcı kabul testi. Rapor §8.

**A12. Ekip nasıl çalıştı?**
Her iş issue + PR. `main`'e doğrudan push yok, CI yeşil olmadan birleşmez. Kod incelemesinde gerçek hatalar
bulundu ve düzeltildi (rapor §6.3).

---

## B. Kişi 1 — Buğra (altyapı, kimlik, güvenlik, kurulum)

**B1. Program.cs'te middleware sırası neden önemli?**
İstek hattı yukarıdan aşağı çalışır. `UseRouting` önce gelmeli ki istek sınırı hangi action'a gittiğini
bilsin; `UseAuthentication` (kim?) `UseAuthorization`'dan (izinli mi?) önce gelmeli. `Program.cs:38-67`.

**B2. Parola ve kilitleme kuralları nerede?**
`Web/Guvenlik/KimlikKurulumu.cs:22-31`: en az 8, büyük/küçük/rakam; 5 hatada 15 dk kilit. Girişte
`lockoutOnFailure: true` (`HesapController.cs:86`).

**B3. CSRF nasıl engelleniyor?**
Global `AutoValidateAntiforgeryTokenAttribute` (`Program.cs:15`): tüm POST'lar jeton ister. Razor formlara
jetonu otomatik koyar. Ayrıca çerez `SameSite=Lax`. Test: CSRF'siz POST → 400.

**B4. Rol ile politika farkı?**
Rol: kullanıcının etiketi (Vatandas...). Politika: kural; birden fazla şartı birleştirebilir. Ör.
`BirimPersoneli` politikası rol + `birim_id` claim'i ister (`KimlikKurulumu.cs:61`). `PersonelEkrani`:
yönetici **veya** birimli personel.

**B5. Personelin birimi nereden biliniyor?**
Giriş anında `KullaniciClaimFabrikasi` (`Infrastructure/Kimlik/KullaniciClaimFabrikasi.cs:26-28`) çereze
`birim_id` claim'i ekler. Controller `ErisimKurallari.BirimiAl(User)` ile okur. Formdan gelen birime güvenilmez.

**B6. IDOR nedir, nasıl önlediniz?**
Adresteki numarayı değiştirip başkasının kaydını görme. Her kayıt için `ErisimKurallari.ErisebilirMi`
(`Core/Yetki/ErisimKurallari.cs:37`): yönetici hepsi, personel kendi birimi, vatandaş kendi kaydı. Yetkisizse
**404** döneriz (403 değil) ki başkasının takip numarasının var olup olmadığı anlaşılmasın.

**B7. Rate limiting nasıl?**
`Web/Guvenlik/IstekSinirlari.cs`: IP başına sabit pencere. Giriş 10/dk, başvuru 5/dk, sorgu 30/dk. Aşılınca
429 ve `Retry-After`. Değerler `appsettings`'ten değişir.

**B8. Yöneticinin bir hesabın rolünü değiştirmesi nasıl güvenli?**
`HesapYonetimi.DegistirAsync` (`Infrastructure/Kimlik/HesapYonetimi.cs:47`): Serializable transaction, yalnız
etkin yönetici, kendi hesabını değiştiremez, `ConcurrencyStamp` ile araya giren değişikliği reddeder,
`UpdateSecurityStampAsync` ile hedefin açık oturumu anında düşer (`ValidationInterval = 0`,
`KimlikKurulumu.cs:43`), denetim satırı aynı transaction'da.

**B9. Parolalar depoda mı?**
Hayır. Örnek hesap parolaları user-secrets veya `.env` (`.env.ornek` şablon). Docker'daki SA parolası da
`.env`'den ezilebilir. Bağlantı dizesi ortam değişkeniyle verilir.

**B10. CI ne yapıyor?**
`.github/workflows/ci.yml`: derleme, eksik migration kontrolü, SQL Server 2022 ile testler, Docker compose ile
temiz kurulum, sayfaların açıldığı kontrolü, yedekten geri yükleme provası.

**B11. Denetim izi (geçmiş) nasıl tutuluyor?**
`Infrastructure/Services/BasvuruDenetimi.cs:24`: her olay `DenetimKayitlari`'na kim / ne zaman / IP /
eski–yeni JSON olarak yazılır. Geçmiş ekranları `GecmisAsync` (satır 40) ile buradan okur.

**B12. Migration nasıl uygulanıyor?**
Docker ve geliştirmede uygulama açılırken `VeritabaniHazirlayici.HazirlaAsync` → `MigrateAsync`
(`Infrastructure/Data/VeritabaniHazirlayici.cs:38`). CI'da `dotnet ef database update`.

---

## C. Kişi 2 — Süleyman (vatandaş ekranları)

**C1. Başvuru formu nerede, kaç adım?**
`Views/Basvuru/Olustur.cshtml`, 4 adım: kategori ve detay → konum (mahalle + harita + adres) → fotoğraf →
onay (telefon, KVKK, özet). Adım geçişi ve kontrol `wwwroot/js/portal.js:91-130`.

**C2. Doğrulama hem istemcide hem sunucuda mı? Neden?**
Evet. İstemci (JS + `asp-validation`) kullanıcıya anında hata gösterir; ama tarayıcı atlatılabilir, bu yüzden
esas olan sunucu: `BasvuruFormu` öznitelikleri (`Models/BasvuruModelleri.cs:13-62`) ve servis içindeki
`BasvuruDogrulamaKurallari.OlusturmaDtoDogrula`.

**C3. Harita nasıl çalışıyor?**
Leaflet, `portal.js:218` `haritayiKur`. Harita Batman sınır kutusuna kilitli (`maxBounds`), işaretçi
sürüklenebilir ve klavyeyle oynatılabilir. Mahalle seçilince harita oraya gider. Seçilen nokta gizli
`Enlem`/`Boylam` alanlarına yazılır; sunucu tekrar kontrol eder (`KonumuOku`).

**C4. Enlem/Boylam neden metin olarak alınıyor?**
Türkçe kültürde ondalık ayırıcı virgül. "37.887" sayı olarak bağlansaydı 37887 olurdu. Metin alınıp
`InvariantCulture` ile okunuyor (`BasvuruModelleri.cs:41-48`, `BasvuruController.KonumuOku`). Testli.

**C5. "Gönder"e iki kez basılırsa?**
JS düğmeyi kilitler (`portal.js:79-81`). JS kapalıysa veya geri tuşuyla tekrar gönderilirse sunucu aynı
vatandaşın 2 dk içindeki aynı metinli ikinci gönderimini yeni kayıt saymaz, ilk takip numarasını gösterir.

**C6. Girişsiz sorgu ekranı ne gösterir, ne göstermez?**
Gösterir: durum, kategori, tarihli zaman çizelgesi. Göstermez: ad, telefon, açıklama, fotoğraf, personel
notu (KVKK, FR-22). Yanlış bilgide tek tip "Bilgiler eşleşmedi." (`BasvuruController.cs:238`).

**C7. Sorgu neden POST?**
GET olsa telefon hanesi adres çubuğunda, tarayıcı geçmişinde ve sunucu loglarında görünürdü.

**C8. Mobil uyum?**
Bootstrap ızgara + `portal.css`. 375 px'te 5 sayfada yatay kayma olmadığı denendi.

**C9. XSS'e karşı ekranda ne yapıldı?**
Razor `@` çıktıyı otomatik HTML-kodlar. JS'te veri `innerHTML` yerine `textContent` ile yazılır
(`portal.js:356-377`).

---

## D. Kişi 3 — Ahmet (iş kuralları, başvuru servisi) — "backend neler yaptı?"

**D1. Backend'in ana parçaları?**
- Sözleşme: `Core/Interfaces/IBasvuruService.cs` (listele, getir, oluştur, durum güncelle, anonim sorgu,
  Başvurularım, sahiplikli detay, çift gönderim kontrolü).
- Gerçek servis: `Infrastructure/Services/BasvuruService.cs` (EF Core ile `Basvurular` tablosu).
- İş kuralları (saf C#): `Core/Enums/BasvuruGecisKurallari.cs`, `BasvuruDogrulamaKurallari.cs`,
  `BasvuruTakipKurallari.cs`, `BasvuruAtamaKurallari.cs`.
- Veri taşıyıcılar: `Core/DTOs/BasvuruDtos.cs`.

**D2. DTO nedir, neden entity'yi doğrudan ekrana vermiyorsunuz?**
DTO (Data Transfer Object), katmanlar arası taşınan sade veri sınıfı. Entity veritabanı biçimidir (ör. durum
metin, konum kodlu). DTO ekrana uygun biçimdir (enum durum, ayrıştırılmış mahalle/birim). Dönüşüm
`BasvuruService.DtoyaDonustur` (`BasvuruService.cs:274`). Ayrıca ekran istemediği alanları göremez.

**D3. Takip numarası nasıl üretiliyor?**
`BLD-{yıl}-{Id 6 hane}-{Id'nin son hanesi}` (`BasvuruService.cs:104`). Id veritabanından gelir; önce geçici
`TMP-...` ile kaydedilir, Id alınır, gerçek numara yazılır. İkisi tek transaction'da (satır 99–107).
Benzersizliği `TakipNo` sütunundaki benzersiz indeks garanti eder.
*Dikkat:* son hane bir kontrol algoritması değil, Id'nin son hanesidir. Tahmin edilebilir olduğu için sorgu
tek başına takip no ile değil, telefon son 4 haneyle birlikte yapılır.

**D4. Transaction neden?**
İki `SaveChanges` var. Arada hata olursa `TMP-...` numaralı yarım kayıt kalırdı. `BeginTransaction` ...
`Commit` ile ya ikisi birden ya hiçbiri. Hata olursa `using` transaction'ı geri alır.

**D5. Servis neden ekranın doğruladığını tekrar doğruluyor?**
Servis başka yerden de çağrılabilir (test, ileride API). "Ekrana güvenme" ilkesi.
`BasvuruService.cs:66-74`: `OlusturmaDtoDogrula` + kategori ve mahalle gerçekten var mı. Hata →
`ArgumentException` → controller fotoğrafları siler, formu hatayla gösterir.

**D6. Durum güncelleme nasıl?**
`BasvuruService.BasvuruDurumGuncelle` (`BasvuruService.cs:123`): kaydı bul → görülen durum hâlâ aynı mı →
`GecisiDogrula` (geçiş tabloda mı, rol yetkili mi, gerekçe gerekiyorsa var mı) → yeni durum ve birim →
kaydet; eşzamanlılık çakışmasında anlaşılır hata.

**D7. Hangi geçişte gerekçe zorunlu?**
Başka birime yönlendirme, reddetme, itiraz (yeniden açma) ve Çözüldü (çözüm açıklaması)
(`BasvuruGecisKurallari.cs:79, 100, 115, 138`). Personel ekranında not her işlemde zorunlu (5–1000).

**D8. Kim neyi yapabilir (geçişte)?**
İlk atama: Sistem/Yönetici. İşleme alma ve çözme: Birim personeli. Ret: personel/yönetici (Yeni iken yalnız
yönetici). Kapatma: Vatandaş/Sistem/Yönetici. İtiraz: Vatandaş/Yönetici. İşlemi yapan rol **oturumdan**
belirlenir, formdan değil (`BasvuruController.cs` Guncelle).

**D9. Otomatik atama nasıl?**
Her kategori bir birime bağlı (`Core/Sabitler/BaslangicVerisi.cs:31-38`). Başvuru kaydedilince controller
`Sistem` rolüyle `Yeni → Atandı` ve kategorinin birimini gönderir. İş yüküne göre personel seçimi
(`BasvuruAtamaKurallari.EnUygunPersoneliSec`) yazıldı ve test edildi ama %100'de bağlanacak.

**D10. Girişsiz sorgu servisi nasıl?**
`AnonimTakipSorgula` (`BasvuruService.cs:194`): takip no biçimi geçersiz, kayıt yok, telefon tutmuyor → üçü de
`null` (hangisinin yanlış olduğu sızmaz). Sonuç DTO'sunda kişisel veri ve gerekçe yok
(`BasvuruTakipKurallari.AnonimSonucaDonustur`).

**D11. Sahiplik nasıl kontrol ediliyor?**
`KullaniciId` (Identity kullanıcı Id'si, oturumdan) ile. Başta T.C. ile yapılıyordu; tabloda T.C. olmadığı
için Başvurularım boş geliyordu, incelemede düzeltildi (`BasvuruTakipKurallari.SahiplikDogrula`).

**D12. MockBasvuruService ne işe yarıyor?**
Gerçek servis hazır olmadan ekranların ve testlerin çalışması için bellek içi sahte servis. Aynı arayüzü
uygular; uygulamada artık gerçek servis kullanılıyor, Mock yalnız bazı testlerde. `lock` ile aynı anda
çağrılara karşı korunur.

**D13. AsNoTracking ne?**
Yalnız okunan sorgularda EF'in değişiklik takibini kapatır; daha hızlı ve az bellek (NFR-04).

**D14. Durum geçmişi nereden geliyor?**
`DenetimKayitlari` tablosundan (`BasvuruService.DurumGecmisiniGetir`, satır 249): her satırın eski durumu bir
önceki satırın yeni durumu.

---

## E. Kişi 4 — Yusuf (veritabanı, dosya, personel ekranı)

**E1. Tablolar neler?**
Identity tabloları (`AspNetUsers` + `AdSoyad`, `PasifMi`, `BirimId`), `Birimler` (5 müdürlük),
`Basvurular`, `DenetimKayitlari`. Rapor §4.2.

**E2. Code First nedir?**
Tabloyu SQL ile değil C# sınıfıyla tanımlarız. `Core/Entities/Basvuru.cs` + `BasvuruConfiguration.cs`
(uzunluk, indeks, varsayılan) → `dotnet ef migrations add` → migration dosyası → veritabanına uygulanır.

**E3. Migration'lar ve sırası?**
`KimlikBaslangic` → `HesapYonetimi` → `SemaV1` → `BirimBaslangicVerisi` → `BasvuruDurumEszamanlilik`
(`Infrastructure/Data/Migrations/`). CI, model değişip migration unutulursa kırmızı olur.

**E4. Neden ayrı MahalleId/BirimId sütunu yok?**
SemaV1 bunlarsız kurulmuştu; teslimden hemen önce yeni sütun + veri taşıma riski almamak için
`Konum` sütununda `M:101;B:1|adres` biçiminde saklıyoruz, servis ayrıştırıyor (`BasvuruService.cs:318, 336`).
Bilinçli ödün; %100'de ayrı sütunlara taşınacak. Bu yüzden adres en çok 480 karakter.

**E5. Fotoğraflar nerede, neden orada?**
`App_Data/Fotograflar/yyyy/MM/<GUID>.uzantı` — `wwwroot` (herkese açık klasör) **dışında**. Doğrudan adresle
indirilemez; `/Basvuru/Fotograf?id=...&sira=0` önce yetkiyi kontrol eder, sonra dosyayı akış olarak verir
(`BasvuruController.cs:213`), `Cache-Control: private, no-store`.

**E6. Sahte dosya nasıl yakalanıyor?**
`DosyaDepolamaServisi.KaydetAsync` (`Infrastructure/Services/DosyaDepolamaServisi.cs:22`): boyut ≤5 MB,
uzantı listesi, içerik türü, okunan gerçek boyut, **dosya imzası** (JPEG `FF D8 FF`, PNG `89 50 4E 47...`,
WebP `RIFF....WEBP`). Adı `.png` olan bir betik reddedilir (testli).

**E7. Path traversal?**
`GuvenliTamYol` (satır 142): yol tam yola çevrilir, kök klasörün dışına çıkıyorsa (`../../`) reddedilir.
Ayrıca dosya yolu istemciden alınmaz; istemci yalnız sıra numarası gönderir.

**E8. Personel paneli nasıl çalışıyor?**
`BasvuruController.Personel` (satır 259): yönetici hepsini, personel yalnız kendi biriminin kayıtlarını görür.
Her satırda yalnız sunucunun kabul edeceği sonraki durumlar listelenir (`SonrakiDurumlar`). Modal pencere
(`Views/Basvuru/Personel.cshtml`, `portal.js:291`) detay, fotoğraf ve geçmişi gösterir.

**E9. İki personel aynı anda güncellerse?**
İyimser kilitleme, iki katman: (1) form ekranda görülen durumu gönderir, değiştiyse servis reddeder
(`BasvuruService.cs:136`); (2) `Durum` sütunu eşzamanlılık belirteci (`BasvuruConfiguration.cs`
`.IsConcurrencyToken()`), EF `UPDATE ... WHERE Durum = @eski` yazar, araya giren yazmada
`DbUpdateConcurrencyException` → anlaşılır hata (satır 155–163). Personel "sayfayı yenileyin" mesajını görür.

**E10. İyimser / kötümser kilitleme farkı?**
Kötümser: okurken kilitle, başkası bekler (yavaş, kilitlenme riski). İyimser: kilitlemeden oku, yazarken
"ben okuduğumdan beri değişti mi?" diye kontrol et; çakışma nadirse daha uygun.

**E11. Neden rowversion kullanmadınız?**
Çakışma sayılan tek şey durum değişikliği. `Durum`'u belirteç yapmak yeni sütun gerektirmedi (migration boş,
yalnız model değişti).

**E12. Birim ve kategori verisi nerede?**
`Core/Sabitler/BaslangicVerisi.cs`: 5 birim, 5 kategori → birim, 9 mahalle koordinatı, Batman sınır kutusu.
Birimler `BirimBaslangicVerisi` migration'ıyla veritabanına da girer.

---

## F. Kişi 5 — Serhat (yönetim paneli, istatistik, test)

**F1. G1–G5 nedir, nasıl hesaplanıyor?**
G1 açık (Yeni+Atandı+İşlemde), G2 bugünkü, G3 durum dağılımı, G4 kategori dağılımı, G5 son 7 gün.
`Infrastructure/Services/IstatistikServisi.cs:16-44`. Tanımlar `docs/analiz/gostergeler.md`.

**F2. "Bugün" hangi saate göre?**
Türkiye saati (Europe/Istanbul; bulunamazsa UTC+3). Kayıtlar UTC saklanır, gösterge hesabında çevrilir
(`IstatistikServisi.cs:46-59`). Yoksa gece 00:00–03:00 arası başvurular önceki güne sayılırdı.

**F3. Panel gerçek veriyle mi?**
Evet. `IstatistikServisi`, `IBasvuruService.TumBasvurulariGetir()`'den okur; DI'da gerçek EF servisi var.
`SahteIstatistikServisi` yalnız tasarım/test için duruyor.

**F4. Grafikler?**
`Views/Yonetim/Index.cshtml`, Chart.js (G3 halka, G4 çubuk, G5 çizgi). Panel yalnız `Yonetici` politikasıyla
açılır (`YonetimController`), diğer roller 403.

**F5. Test türleri ve sayıları?**
Birim, entegrasyon (`WebApplicationFactory` ile uygulama bellekte çalışır, gerçek HTTP), veritabanı (gerçek SQL
Server), güvenlik. 178 test. Dağılım rapor §6.1, belge `docs/test/test-raporu.md`.

**F6. SQLite ile test yetmiyor mu?**
Hayır: SQLite sütun uzunluğunu denetlemez. 500 karakterlik adres SQLite testlerinde geçiyor ama SQL Server'da
kaydı çökertiyordu. Bu yüzden kritik testler gerçek SQL Server'da da çalışıyor (`SkippableFact`,
`VeritabaniOrtami`).

**F7. Eşzamanlılık nasıl test edildi?**
(1) Portal testi: iki personel istemcisi, ikincisi eski ekrandan → reddedilir, denetime yazılmaz.
(2) Servis testi: aynı veritabanına iki ayrı `DbContext` (iki istek gibi); biri yazdıktan sonra diğeri yazınca
`DbUpdateConcurrencyException`. Test raporu §2, TS-EZ-1/2.

**F8. Kabul kriterleri nerede?**
`docs/test/kabul-kriterleri.md`: %60 için K60-01..07, %100 için K100-01..05; her birinin sahibi ve testi.

**F9. UAT yapıldı mı?**
Geliştirici provası yapıldı (`docs/test/kullanici-kabul.md`). Gerçek kullanıcılarla oturum %100'de (#45).
Dürüst cevap: "henüz yapılmadı, planı hazır".

---

## G. Zor / tuzak sorular

**G1. "Bu kodu sen mi yazdın? Aç, anlat."**
Kendi bölümünüzün dosyasını açın, yukarıdan aşağı ne yaptığını anlatın. Bilmediğiniz bir satırda "bunu
ekip arkadaşım X yazdı, şu işi yapıyor" deyin; uydurmayın.

**G2. "Yapay zekâ kullandınız mı?"**
Dürüst olun. Ne için kullandığınızı (ör. kod incelemesi, hata bulma, belge) ve her değişikliği testle
doğruladığınızı söyleyin. Kodu anlatabiliyor olmanız esas.

**G3. "Telefonun son 4 hanesi güvenli mi? 10.000 ihtimal."**
Tek başına değil; takip no ile birlikte, IP başına dakikada 30 sorgu sınırıyla ve dönen veri asgari (ad,
telefon, açıklama yok). Risk/kolaylık dengesi; %100'de istenirse SMS doğrulama eklenebilir.

**G4. "Takip numarası tahmin edilebilir değil mi?"**
Evet sıralı; bu yüzden tek başına sorgu yetmiyor, telefon son 4 hane de gerekiyor ve sorgu sınırlı. Giriş
yapan vatandaş için sahiplik `KullaniciId` ile.

**G5. "Transaction FR-14'teki gibi her şeyi kapsıyor mu?"**
Hayır, kısmen: başvuru + takip no tek transaction. Denetim satırı ve otomatik atama ayrı adım. Atama
başarısız olursa başvuru "Yeni" kalır ve uygulama loguna uyarı yazılır; yönetici personel panelinde tüm
kayıtları gördüğü için bu kaydı da görür. %100'de tek transaction'a alınabilir.

**G6. "Rate limit değerleri SRS'tekiyle aynı mı?"**
Hayır: SRS başvuru için 10 dakikada 5, sorgu için 5 dakikada 10 diyor; uygulamada başvuru dakikada 5, sorgu
dakikada 30. Değerler `appsettings.json` `IstekSiniri` bölümünden kod değişmeden SRS'e eşitlenebilir.
Bilinen fark, %100'de düzeltilecek.

**G7. "Neden 404 dönüyorsunuz, 403 değil?"**
403 "kayıt var ama sana yasak" der; böylece saldırgan hangi takip numaralarının var olduğunu öğrenir. 404
ikisini ayırt ettirmez. (Personel güncellemesinde başka birimin kaydına 403 dönüyoruz çünkü personel o kaydın
varlığını zaten listeden bilmiyor; ileride 404'e çekilebilir.)

**G8. "Çift gönderim koruması aynı anda gelen iki isteği yakalar mı?"**
Aynı milisaniyede gelen iki istek teorik olarak ikisini de kaydedebilir (kontrol ile kayıt arasında kilit
yok). Pratikte JS düğme kilidi ve dakikada 5 başvuru sınırı bunu önler. Bilinen sınır, test raporunda yazılı.

**G9. "Mock servisle test etmek gerçek testi mi?"**
Mock, iş kuralını veritabanından bağımsız test eder. Gerçek davranış için ayrıca `BasvuruServisiTestleri`
gerçek servisle (SQLite + SQL Server) ve portal testleri uçtan uca çalışıyor.

**G10. "Neden SPA (React) değil?"**
Proje kısıtı sunucu tarafı render (MVC). Yetki, doğrulama ve CSRF tek yerde, sunucuda; JS yalnız kolaylık.

---

## H. Sunumdan önce son kontrol listesi

- [ ] `git pull` → `main` güncel.
- [ ] `dotnet test` → 178/178.
- [ ] `docker compose up --build` veya `dotnet run` ile uygulama açılıyor.
- [ ] Demo hesapları (yönetici, personel, vatandaş) ile giriş yapılabiliyor.
- [ ] Demo akışı bir kez baştan sona denendi (`docs/test/kontrol2-demo.md`).
- [ ] Herkes kendi bölümündeki 3 dosyayı açıp anlatabiliyor.
