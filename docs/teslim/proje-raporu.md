# BelediyeBaşvuru — %60 Proje Raporu

**Batman Belediyesi Vatandaş Talep ve Şikâyet Portalı**

Yazılım Mühendisliği Laboratuvarı · Kontrol 2 · 7 Aralık 2026

| Kişi | Ad | Rol |
|---|---|---|
| Kişi 1 | Buğra Doğan | Takım lideri: altyapı, kimlik ve yetki, güvenlik, CI, kurulum |
| Kişi 2 | Süleyman Aydoğdu | Ön yüz: vatandaş ekranları, başvuru formu, harita |
| Kişi 3 | M. Ahmet Cihan | Arka yüz: başvuru servisi, durum makinesi, atama, takip |
| Kişi 4 | Yusuf Demir | Veritabanı, dosya yükleme, birim personel ekranı |
| Kişi 5 | Serhat Nas | Yönetim paneli, istatistik, test, raporlama |

Depo: `github.com/zhao12yan/BelediyeBasvuru` · Dal: `main`

> Bu rapor, sunumda sorulabilecek "bu nerede, nasıl çalışıyor?" sorularına cevap verecek ayrıntıdadır.
> Dosya yolları depo köküne göredir; `Dosya.cs:120` biçimindeki numaralar o satırı gösterir.

---

## İçindekiler

1. Proje özeti
2. Planlama (süreç modeli, takvim, ekip)
3. Sistem çözümleme (gereksinimler, roller, durum makinesi)
4. Tasarım (mimari, katmanlar, veritabanı, güvenlik)
5. Gerçekleştirim (kod haritası, istek akışları, kişi bazında modüller)
6. Doğrulama ve geçerleme (testler, elle denemeler)
7. Kurulum ve bakım
8. %60 durumu: tamamlananlar, eksikler, %100 planı
9. Ek: dosya dizini

---

## 1. Proje özeti

Batman'da yaşayan vatandaşlar yol çukuru, çöp, su kaçağı, park bakımı veya kaldırım işgali gibi sorunları
fotoğraf ve harita konumuyla belediyeye bildirir. Başvuru kategorisine göre ilgili müdürlüğe **otomatik
atanır**. Birim personeli başvuruyu işler ve her adımı not düşerek kaydeder. Vatandaş durumu giriş yaparak
"Başvurularım" sayfasından ya da **giriş yapmadan** takip numarası ve telefonunun son 4 hanesiyle izler.
Yönetici panelde açık başvuru sayısı, günlük başvuru, durum ve kategori dağılımı ve 7 günlük eğilim
göstergelerini (G1–G5) görür.

**Teknoloji:** ASP.NET Core MVC (.NET 10), Entity Framework Core, SQL Server 2022, ASP.NET Core Identity,
Razor görünümleri + Bootstrap + sade JavaScript, Leaflet (harita), Chart.js (grafik), xUnit (test),
Docker Compose (kurulum), GitHub Actions (CI).

**Sayılarla %60 sürümü (5 Aralık):** 3 proje katmanı · 5 controller · 14 Razor sayfası · 5 migration ·
**178 otomatik test (178/178 geçiyor, gerçek SQL Server dahil)** · ortak sürüm PR #58–#76 ile birleşti.

---

## 2. Planlama

### 2.1 Süreç modeli: artımlı geliştirme

Yönergedeki altı yaşam döngüsü adımı (Planlama, Sistem Çözümleme, Tasarım, Gerçekleştirim, Doğrulama ve
Geçerleme, Kurulum ve Bakım) korunur. Gerçekleştirim iki artımda yapılır:

| Evre | Tarih | Kapsam | Kontrol |
|---|---|---|---|
| Evre 0: Planlama ve çözümleme | 19 Eki – 1 Kas | Kapsam, SRS, use case, ER, durum makinesi | Kontrol 1 (2 Kas) |
| **Artım 1: Temel akış (%60)** | 2 Kas – 5 Ara | Başvuru → atama → durum → takip → istatistik | **Kontrol 2 (7 Ara)** |
| Artım 2: Sağlamlaştırma (%100) | 7 – 21 Ara | Bildirim, ileri istatistik, kabul testi, kılavuzlar | Kontrol 3 (21 Ara) |

**Neden artımlı?** Ders üç kontrol noktasıyla değerlendiriliyor ve her kontrolde çalışan bir sürüm gerekiyor.
Beş kişilik, haftada 6–10 saat ayırabilen bir ekipte saf şelale hataların sonda fark edilmesi riskini taşır.
Gereksinimler baştan büyük ölçüde belli olduğu için tamamen çevik bir modele (Scrum) gerek görülmedi.

### 2.2 Çalışma kuralları

- Her iş bir GitHub issue'su ve bir PR ile yapılır. Dal adı `kisiN/kisa-aciklama`.
- `main` dalına doğrudan push yok: PR + yeşil CI. İş kuralı içeren her PR en az bir xUnit testi içerir.
- Modüller arası bağımlılık önce **arayüz + sahte (mock) servisle** çözüldü: ör. `IBasvuruService` ilk önce
  `MockBasvuruService` ile, sonra gerçek `BasvuruService` ile çalıştı. Ekranlar hiç değişmedi, yalnız
  DI satırı değişti (`src/BelediyeBasvuru.Infrastructure/DependencyInjection.cs:42`).
- Parola ve bağlantı dizesi depoya girmez (user-secrets, `.env`).
- Haftalık toplantı kararları `docs/toplanti-notlari.md`, takvim `docs/planlama/gantt-v3.md`.

### 2.3 Haftalık görevler

Görevler H1–H9 haftalarına ve Kişi 1–5'e bölündü (issue başlıkları `[H4-K3] ...` biçiminde). %60 için 10
görev issue'su kanıt yorumuyla kapatıldı (#24, #27, #28, #31, #35, #36, #40, #41, #42, #43), ayrıca #30,
#34, #38, #39 PR'larla kapandı.

---

## 3. Sistem çözümleme

### 3.1 Kullanıcı rolleri

| Rol | Kod adı | Ne yapar |
|---|---|---|
| Vatandaş | `Vatandas` | Kayıt olur, başvuru açar, kendi başvurularını görür |
| Birim personeli | `BirimPersoneli` | Yalnız **kendi birimine** atanmış başvuruları görür ve işler |
| Yönetici | `Yonetici` | Tüm başvurular, G1–G5 paneli, kullanıcı rol/birim yönetimi |
| Sistem | `Sistem` (yalnız iş kuralında) | Otomatik atamayı yapan "kullanıcı" |
| Girişsiz ziyaretçi | — | Takip no + telefon son 4 hane ile sorgu |

Roller migration ile veritabanına sabit Id'lerle eklenir
(`src/BelediyeBasvuru.Infrastructure/Data/Configurations/RolYapilandirmasi.cs`).
Rol adları tek yerde: `src/BelediyeBasvuru.Core/Yetki/Roller.cs`.

### 3.2 Temel fonksiyonel gereksinimler ve karşılanma durumu

| Kod | Gereksinim | %60 durumu | Nerede |
|---|---|---|---|
| FR-01..03 | Kayıt, parola kuralı, 5 hatada 15 dk kilit | ✔ | `Web/Guvenlik/KimlikKurulumu.cs:19-36` |
| FR-04/05 | 3 rol; personel tek birime bağlı, yalnız kendi birimini görür | ✔ | `Core/Yetki/ErisimKurallari.cs:37` |
| FR-10/11 | Giriş yapmış vatandaş başvuru açar; kategori, başlık 5–120, açıklama 20–2000, mahalle, harita (Batman içi) | ✔ | `Web/Models/BasvuruModelleri.cs:13`, `BasvuruController.cs:56` |
| FR-12 | İstemci + sunucu doğrulaması, sunucu esas | ✔ | `portal.js:112`, `BasvuruDogrulamaKurallari.cs:25` |
| FR-13 | JPG/PNG/WebP, ≤5 MB, dosya imzası kontrolü | ✔ (yeniden kodlama / EXIF silme %100'e) | `DosyaDepolamaServisi.cs:22` |
| FR-14 | Tek transaction | Kısmen: başvuru kaydı + takip no tek transaction; denetim ve atama ayrı adım | `BasvuruService.cs:99` |
| FR-15 | Benzersiz takip numarası | ✔ `BLD-2026-000123-3` | `BasvuruService.cs:104` |
| FR-16, FR-23 | Başvuru ve sorgu istek sınırı (429) | ✔ (değerler: başvuru 5/dk, sorgu 30/dk, giriş 10/dk; ayardan değişir) | `Web/Guvenlik/IstekSinirlari.cs:22` |
| FR-20..22 | Girişsiz sorgu, tek tip "Bilgiler eşleşmedi", kişisel veri ve personel notu gösterilmez | ✔ | `BasvuruController.cs:238` |
| FR-24 | Başvurularım | ✔ | `BasvuruController.cs:185` |
| FR-30 | Kategoriye göre birime otomatik atama | ✔ birim düzeyinde (personel iş yükü seçimi %100'e) | `BasvuruController.cs` Olustur sonu |
| FR-32/33 | Geçiş tablosu sunucuda; gerekçe zorunlulukları | ✔ | `Core/Enums/BasvuruGecisKurallari.cs:11, 42` |
| FR-34 | Her durum değişikliği geçmişe yazılır | ✔ `DenetimKayitlari` | `Infrastructure/Services/BasvuruDenetimi.cs:24` |
| FR-35 | Eşzamanlı güncellemede iyimser kilitleme | ✔ (5 Ara) | `BasvuruService.cs:123-166` |
| FR-40..42 | SignalR canlı bildirim | ✘ %100'e | — |
| FR-52 | Personel ekranında telefon maskeleme | ✘ %100'e | — |
| FR-61 | Yönetici rol atar, personeli birime bağlar, pasifleştirir | ✔ | `Infrastructure/Kimlik/HesapYonetimi.cs:47` |
| FR-63 | İstatistik paneli | ✔ G1–G5 (G6–G9 %100'e) | `Infrastructure/Services/IstatistikServisi.cs:16` |
| FR-64 | Denetim kaydı: kim / ne / ne zaman / IP / eski–yeni | ✔ (hesap ve başvuru olayları) | `DenetimKayitlari` tablosu |

### 3.3 Başvuru durum makinesi

Ana yol: **Yeni → Atandı → İşlemde → Çözüldü → Kapatıldı**. İzin verilen tüm geçişler:

| Şu anki durum | Hedef | Kim yapabilir | Gerekçe |
|---|---|---|---|
| Yeni | Atandı (ilk atama) | Sistem, Yönetici | Hedef birim zorunlu |
| Yeni | Reddedildi | Yalnız Yönetici | Zorunlu |
| Atandı | İşlemde | Birim personeli | — |
| Atandı / İşlemde | Atandı (başka birime) | Birim personeli, Yönetici | Zorunlu, birim farklı olmalı |
| Atandı / İşlemde | Reddedildi | Birim personeli, Yönetici | Zorunlu |
| İşlemde | Çözüldü | Birim personeli | Çözüm açıklaması zorunlu |
| Çözüldü | Kapatıldı | Vatandaş, Sistem, Yönetici | — |
| Çözüldü | İşlemde (itiraz) | Vatandaş, Yönetici | Zorunlu |

İzin verilen geçişler tek bir `switch` ifadesinde: `src/BelediyeBasvuru.Core/Enums/BasvuruGecisKurallari.cs:11-31`.
Rol ve gerekçe kuralları aynı dosyada `GecisiDogrula` (satır 42–145). Tabloda olmayan her geçiş sunucuda
reddedilir; arayüzde düğmeyi gizlemek tek başına yeterli sayılmaz (FR-32). Personel ekranındaki seçenek
listesi de aynı fonksiyonla süzülür (`BasvuruController.cs:354` `SonrakiDurumlar`).

Durumlar: `src/BelediyeBasvuru.Core/Enums/BasvuruDurumu.cs` (Yeni=1, Atandi=2, Islemde=3, Cozuldu=4,
Kapatildi=5, Reddedildi=6).

### 3.4 Göstergeler (G1–G5)

| Kod | Gösterge | Hesap |
|---|---|---|
| G1 | Açık başvuru | Yeni + Atandı + İşlemde |
| G2 | Bugünkü başvuru | Türkiye saatine göre bugün oluşturulan |
| G3 | Durum dağılımı | Her durumun adedi (sıfırlar dahil) |
| G4 | Kategori dağılımı | 5 kategorinin adedi |
| G5 | 7 günlük eğilim | Son 7 günün günlük adedi |

Tanımlar: `docs/analiz/gostergeler.md`. Kod: `IstatistikServisi.cs:16-44`.

---

## 4. Tasarım

### 4.1 Katmanlı mimari (3 proje)

```
 ┌──────────────────────────────────────────────────────────────┐
 │ BelediyeBasvuru.Web  (sunum katmanı)                          │
 │  Controllers, Views (Razor), wwwroot (CSS/JS), Guvenlik/      │
 │  Program.cs: servis kayıtları + istek hattı (middleware)      │
 └───────────────┬──────────────────────────────────────────────┘
                 │ kullanır
 ┌───────────────▼──────────────────────────────────────────────┐
 │ BelediyeBasvuru.Infrastructure  (veri ve dış dünya)           │
 │  AppDbContext, Configurations, Migrations, Services/          │
 │  (BasvuruService, BasvuruDenetimi, DosyaDepolamaServisi,      │
 │   IstatistikServisi), Kimlik/ (HesapYonetimi, claim fabrikası)│
 └───────────────┬──────────────────────────────────────────────┘
                 │ uygular
 ┌───────────────▼──────────────────────────────────────────────┐
 │ BelediyeBasvuru.Core  (iş kuralları, hiçbir şeye bağımlı değil)│
 │  Entities, DTOs, Interfaces, Enums/*Kurallari, Yetki, Sabitler│
 └──────────────────────────────────────────────────────────────┘
```

**Kural:** Bağımlılık yalnız içe doğrudur (Web → Infrastructure → Core). Core, EF Core veya ASP.NET'i
tanımaz; iş kuralları (`BasvuruGecisKurallari`, `BasvuruDogrulamaKurallari`, `ErisimKurallari`) saf C# olduğu
için veritabanısız test edilir. Web, servisleri **arayüz** üzerinden kullanır (`IBasvuruService`,
`IDosyaDepolamaServisi`, `IBasvuruDenetimi`, `IIstatistikServisi`); hangi sınıfın verileceğine
`DependencyInjection.cs` karar verir (Dependency Injection / bağımlılık enjeksiyonu).

**Neden MVC + Razor, neden SPA değil?** Proje kısıtı (MK-2) sunucu tarafı render. Sayfalar sunucuda
oluşturulduğu için doğrulama, yetki ve CSRF tek yerde, sunucuda yapılır. JavaScript yalnız formu adımlara
bölme, harita ve önizleme gibi kolaylıklar için kullanılır; JS kapalıyken de form çalışır.

### 4.2 Veritabanı

SQL Server, EF Core **Code First**: C# sınıfları + yapılandırma → migration → tablo.

| Tablo | Kaynak | Önemli sütunlar |
|---|---|---|
| `AspNetUsers` | Identity + `Kullanici` | `AdSoyad`, `PasifMi`, `BirimId` (FK → Birimler, silmede Restrict) |
| `AspNetRoles` | Identity | 3 rol, sabit Id ile migration'da |
| `AspNetUserRoles`, `AspNetUserClaims`, ... | Identity | |
| `Birimler` | `Birim` | `Id`, `Ad`, `AktifMi` — 5 müdürlük başlangıç verisiyle |
| `Basvurular` | `Basvuru` | `TakipNo` (benzersiz indeks, 30), `AdSoyad`, `Telefon`, `Email`, `Baslik` (120), `Aciklama` (2000), `Kategori` (100), `Konum` (500), `FotografYolu` (500), `Enlem`, `Boylam`, `Durum` (30, **eşzamanlılık belirteci**), `OlusturulmaTarihi`, `KullaniciId` |
| `DenetimKayitlari` | `DenetimKaydi` | `ZamanUtc`, `Islem`, `YapanId`, `HedefId`, `Ip`, `EskiDeger` (JSON), `YeniDeger` (JSON) |

Dosyalar:
- Varlıklar: `src/BelediyeBasvuru.Core/Entities/Basvuru.cs`, `Birim.cs`, `Kullanici.cs`
- Yapılandırma: `src/BelediyeBasvuru.Infrastructure/Data/Configurations/BasvuruConfiguration.cs` (uzunluklar, indeks, eşzamanlılık)
- Bağlam: `src/BelediyeBasvuru.Infrastructure/Data/AppDbContext.cs` (`IdentityDbContext<Kullanici>`'dan türer)
- Migration'lar (sırayla): `KimlikBaslangic` (Identity + roller) → `HesapYonetimi` (PasifMi, denetim tablosu)
  → `SemaV1` (Basvurular, Birimler) → `BirimBaslangicVerisi` (5 birim) → `BasvuruDurumEszamanlilik`.

**Bilinçli ödün (sorulabilir):** `Basvurular` tablosunda ayrı `MahalleId` ve `BirimId` sütunu yok. Şema
(SemaV1) bunlar düşünülmeden kurulmuştu; teslime iki gün kala yeni migration ve veri taşıma riski almamak için
mahalle, birim ve adres `Konum` sütununda `M:101;B:1|Okul karşısı` biçiminde saklanır ve
`BasvuruService.KonumMetniAyir` (`BasvuruService.cs:336`) ile ayrıştırılır. Bu yüzden adres sınırı 480
karakterdir (500 − ön ek). %100'de ayrı sütunlara taşınacak.

**Kategori, mahalle, birim listeleri** tek yerde: `src/BelediyeBasvuru.Core/Sabitler/BaslangicVerisi.cs`
(5 birim, 5 kategori → birim eşlemesi, 9 mahalle/ilçe koordinatı, Batman sınır kutusu 37.4–38.6 K, 40.8–41.9 D).

### 4.3 Güvenlik tasarımı

| Tehdit | Önlem | Kod |
|---|---|---|
| Parola tahmini | 8+ karakter, büyük/küçük/rakam; 5 hatada 15 dk kilit; giriş 10 istek/dk | `KimlikKurulumu.cs:22-31`, `HesapController.cs:86` |
| CSRF (başka siteden form) | Tüm POST'larda jeton zorunlu (global filtre), çerez `SameSite=Lax` | `Program.cs:15`, `KimlikKurulumu.cs:49` |
| Çerez çalma (XSS) | `HttpOnly` çerez; Razor çıktıyı otomatik kodlar; JS `textContent` kullanır | `KimlikKurulumu.cs:48`, `portal.js:356-377` |
| Yetkisiz kayıt görme (IDOR) | Her kayıtta sahip / aynı birim / yönetici kuralı; yoksa da yetkisizse de **404** (varlık sızmaz) | `ErisimKurallari.cs:37`, `BasvuruController.cs:197, 213` |
| Başka birimin kaydını güncelleme | Personel birimi oturumdaki `birim_id` claim'inden; formdan değil | `BasvuruController.cs:280`, `KullaniciClaimFabrikasi.cs:26` |
| Kötü amaçlı dosya | Uzantı + içerik türü + dosya imzası (magic byte); GUID ad; **web kökü dışında** (`App_Data/Fotograflar`); `../` engeli; fotoğraf yalnız yetkiyle akış olarak sunulur | `DosyaDepolamaServisi.cs:22-159`, `BasvuruController.cs:213` |
| Takip numarası tahmini | Takip no + telefon son 4 birlikte; tek tip mesaj; sorgu 30 istek/dk; sorgu POST (telefon URL'de görünmez) | `BasvuruController.cs:238` |
| Kişisel veri sızıntısı (KVKK) | Girişsiz sorguda ad, telefon, açıklama, fotoğraf, personel notu yok | `Views/Basvuru/Sorgula.cshtml` |
| Toplu sahte başvuru | Başvuru 5 istek/dk/IP (429) + çift gönderim koruması | `IstekSinirlari.cs:25` |
| Yetkisi alınan kullanıcı | Rol/birim değişince güvenlik damgası yenilenir, eski oturum anında düşer | `KimlikKurulumu.cs:43`, `HesapYonetimi.cs:80` |
| Clickjacking, MIME sniffing | `X-Frame-Options: DENY`, CSP `frame-ancestors 'none'`, `nosniff` | `Web/Guvenlik/GuvenlikBasliklari.cs` |
| Aynı anda iki personel | İyimser kilitleme (aşağıda) | `BasvuruService.cs:123` |
| Gizli bilgi sızıntısı | Parola/bağlantı dizesi depoda yok: user-secrets, `.env` | `docker-compose.yml`, `.env.ornek` |

### 4.4 Eşzamanlılık (iyimser kilitleme) — FR-35

Sorun: Personel A ve B aynı başvuruyu "Birime Atandı" iken açar. A "İşlemde" yapar. B, ekranında hâlâ
"Atandı" görürken "Reddedildi" seçer. Önlem olmasa B'nin işlemi A'nınkini sessizce ezerdi.

İki katman:
1. **Görülen durum:** Personel formu, açıldığı andaki durumu gizli alanla gönderir (`GorulenDurum`,
   `Views/Basvuru/Personel.cshtml`, `portal.js` modal açılışı). Servis, güncel durum farklıysa
   "Bu başvuru siz incelerken başka biri tarafından güncellendi" hatası döner (`BasvuruService.cs:136`).
2. **Veritabanı düzeyi:** `Durum` sütunu EF Core eşzamanlılık belirteci (`BasvuruConfiguration.cs`,
   `.IsConcurrencyToken()`). EF, `UPDATE Basvurular SET ... WHERE Id=@id AND Durum=@okunanDurum` yazar.
   Okuma ile yazma arasında başkası değiştirdiyse etkilenen satır 0 olur, `DbUpdateConcurrencyException`
   fırlar, servis aynı hatayı döner (`BasvuruService.cs:155-163`).

**Neden `rowversion` değil?** Yalnız `Durum` değişikliği çakışma sayılıyor; `Durum`'u belirteç yapmak yeni
sütun ve veri taşıma gerektirmedi (migration boş, yalnız model değişti).

**Çift gönderim:** Vatandaş "Gönder"e iki kez basarsa: tarayıcıda düğme ilk tıklamada kilitlenir
(`portal.js:79-81`); sunucu da aynı vatandaşın 2 dakika içinde aynı başlık + açıklamayla gönderdiği ikinci
formu yeni kayıt saymaz, ilk takip numarasını gösterir (`BasvuruController.cs` Olustur,
`BasvuruService.YakinZamandaAyniBasvuru`).

---

## 5. Gerçekleştirim

### 5.1 Uygulama nasıl açılıyor? (`src/BelediyeBasvuru.Web/Program.cs`)

1. **Servis kayıtları (satır 11–22):** MVC + global CSRF filtresi; `AddInfrastructure` (veritabanı ve
   servisler); `AddKimlik` (Identity, çerez, politikalar); `AddIstekSinirlari` (429).
2. **Veritabanı hazırlığı (30–33):** Ayar açıksa (`Veritabani:BaslangictaHazirla`) migration'lar uygulanır ve
   örnek hesaplar oluşturulur (`Infrastructure/Data/VeritabaniHazirlayici.cs`). Docker ve yerel geliştirmede açık.
3. **İstek hattı — sıra önemli (38–67):** hata sayfası/HSTS → güvenlik başlıkları → HTTPS yönlendirme →
   yönlendirme (routing) → istek sınırı → kimlik doğrulama → yetkilendirme → statik dosyalar → controller.

### 5.2 Bir başvurunun yolculuğu (en çok sorulacak akış)

`POST /Basvuru/Olustur` → `BasvuruController.Olustur` (`src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:56`)

| # | Adım | Kod |
|---|---|---|
| 1 | Tarayıcı: 4 adımlı form, adım geçerken doğrulama, harita, foto önizleme | `Views/Basvuru/Olustur.cshtml`, `wwwroot/js/portal.js:19-275` |
| 2 | CSRF jetonu kontrolü (global filtre) | `Program.cs:15` |
| 3 | İstek sınırı: IP başına dakikada 5 başvuru | `[EnableRateLimiting(IstekSinirlari.Basvuru)]` |
| 4 | Yetki: yalnız `Vatandas` rolü | `[Authorize(Policy = Politikalar.Vatandas)]` |
| 5 | Model doğrulama: başlık 5–120, açıklama 20–2000, telefon `05XXXXXXXXX`, KVKK | `Models/BasvuruModelleri.cs:13-62` |
| 6 | Kategori ve mahalle listede mi, mahalle Batman içinde mi | Olustur başı |
| 7 | Harita noktası: "." ondalıkla okunur (tr-TR'de 37.887 → 37887 hatası önlenir), Batman kutusunda mı | `KonumuOku` |
| 8 | Foto: en çok 3, ≤5 MB, dosya imzası | `FotografMiAsync` (`BasvuruController.cs:374`) |
| 9 | Çift gönderim kontrolü | `YakinZamandaAyniBasvuru` |
| 10 | Fotoğraflar `App_Data/Fotograflar/yyyy/MM/<GUID>.png` olarak kaydedilir | `DosyaDepolamaServisi.KaydetAsync` |
| 11 | Servis doğrulaması (ekrana güvenmez) + transaction içinde kayıt + takip no | `BasvuruService.BasvuruOlustur` (`BasvuruService.cs:61-109`) |
| 12 | Servis reddederse kaydedilen fotoğraflar silinir, form hatayla döner | `catch (ArgumentException)` |
| 13 | Denetim izi: "Yeni" (Vatandaş) | `BasvuruDenetimi.KaydetAsync` |
| 14 | Otomatik atama: Sistem rolüyle `Yeni → Atandı`, kategorinin birimi | `BasvuruDurumGuncelle` |
| 15 | Denetim izi: "Atandı" (Sistem) | |
| 16 | Takip numarası ekranına yönlendirme | `Basarili` |

**Takip numarası neden iki adımda?** Numara veritabanının verdiği `Id`'den üretilir
(`BLD-{yıl}-{Id:000000}-{Id'nin son hanesi}`). Id ancak ilk `SaveChanges`'ten sonra belli olur. Önce geçici
`TMP-...` numarayla kaydedilir, sonra gerçek numara yazılır. İkisi **tek transaction** içinde: arada hata
olursa yarım kayıt kalmaz (`BasvuruService.cs:97-107`).

### 5.3 Personel durum güncellemesi

`POST /Basvuru/Guncelle` → `BasvuruController.Guncelle` (`BasvuruController.cs:280`)

1. Kayıt yoksa 404.
2. Yönetici değilse: personelin birimi (çerezdeki `birim_id`) kaydın birimiyle aynı değilse **403**.
3. Not 5–1000 karakter değilse hata mesajı.
4. İşlemi yapan rol **oturumdan** alınır (formdan değil).
5. `BasvuruService.BasvuruDurumGuncelle`: görülen durum kontrolü → `GecisiDogrula` (rol + gerekçe) →
   kaydet (eşzamanlılık belirteciyle).
6. Başarılıysa denetim izi: eski durum, yeni durum, birim, not, rol, IP.

### 5.4 Girişsiz sorgu

`POST /Basvuru/Sorgula` (`BasvuruController.cs:238`): takip no biçimi `BLD-2026-000123-7`, telefon son 4 hane.
Kayıt yok veya telefon tutmuyor → ikisi de aynı **"Bilgiler eşleşmedi."** mesajı (hangi alanın yanlış olduğu
söylenmez). Eşleşirse durum, kategori ve tarihli zaman çizelgesi gösterilir; personel notu, ad, telefon,
açıklama ve fotoğraf gösterilmez (FR-22, KVKK). IP başına dakikada 30 sorgu.

### 5.5 Kimlik ve yetki

- Identity kurulumu: `src/BelediyeBasvuru.Web/Guvenlik/KimlikKurulumu.cs`.
- Kayıt: `HesapController.Kayit` (`HesapController.cs:31`) yalnız **Vatandaş** hesabı açar (satır 50). Personel
  ve yönetici hesabını yalnız yönetici yetkilendirir (`/KullaniciYonetimi`).
- Giriş: `PasswordSignInAsync(..., lockoutOnFailure: true)` (satır 86).
- Politikalar: `Vatandas`, `BirimPersoneli` (rol + `birim_id` claim'i şart), `Yonetici`, `PersonelEkrani`
  (yönetici veya birimli personel), `KayitErisimi` (`KimlikKurulumu.cs:58-68`).
- `birim_id` claim'i giriş anında çereze eklenir: `Infrastructure/Kimlik/KullaniciClaimFabrikasi.cs:23-28`.
- Kayıt düzeyi yetki tek yerde: `Core/Yetki/ErisimKurallari.cs` (`ErisebilirMi` tek kayıt, `YetkiliOlanlar`
  liste sorgusu için SQL `WHERE`).
- Hesap yönetimi: `Infrastructure/Kimlik/HesapYonetimi.cs:47` — rol, birim ve pasiflik **Serializable
  transaction** içinde değişir, denetim satırı aynı transaction'da yazılır, `UpdateSecurityStampAsync` ile
  eski oturum düşer. Yönetici kendi yetkisini düşüremez; `surum` (ConcurrencyStamp) ile eşzamanlı düzenleme
  engellenir.

### 5.6 Denetim izi (geçmiş)

`Infrastructure/Services/BasvuruDenetimi.cs`: Her başvuru olayı `DenetimKayitlari` tablosuna
`Islem="Basvuru"`, `HedefId="Basvuru:BLD-..."`, eski/yeni değer JSON olarak yazılır (durumlar adıyla, ör.
`"Atandi"`). Hesap değişiklikleri de aynı tabloya yazılır. Personel panelindeki geçmiş, Detay sayfası,
sorgu zaman çizelgesi ve `BasvuruService`'in durum geçmişi hep bu tablodan okunur (`GecmisAsync`, satır 40).

### 5.7 Yönetim paneli

`YonetimController` (`[Authorize(Policy = Yonetici)]`) → `IIstatistikServisi.OzetGetirAsync` →
`Views/Yonetim/Index.cshtml` (G1–G2 kart, G3–G5 Chart.js grafiği). `IstatistikServisi` verisini
`IBasvuruService.TumBasvurulariGetir()`'den alır; gün hesabı Türkiye saatiyle yapılır (UTC+3).

### 5.8 Kişi bazında kod haritası

**Kişi 1 — Buğra Doğan (altyapı, kimlik, güvenlik, kurulum)**

| Konu | Dosya |
|---|---|
| Uygulama başlangıcı ve istek hattı | `src/BelediyeBasvuru.Web/Program.cs` |
| Identity, çerez, politikalar | `src/BelediyeBasvuru.Web/Guvenlik/KimlikKurulumu.cs` |
| İstek sınırı (429) | `src/BelediyeBasvuru.Web/Guvenlik/IstekSinirlari.cs` |
| Güvenlik başlıkları | `src/BelediyeBasvuru.Web/Guvenlik/GuvenlikBasliklari.cs` |
| Kayıt erişim politikası | `src/BelediyeBasvuru.Web/Guvenlik/KayitErisimIsleyicisi.cs` |
| Yetki kuralları, rol adları | `src/BelediyeBasvuru.Core/Yetki/ErisimKurallari.cs`, `Roller.cs` |
| Kayıt / giriş / çıkış | `src/BelediyeBasvuru.Web/Controllers/HesapController.cs`, `Views/Hesap/*` |
| Kullanıcı yönetimi (yönetici) | `Controllers/KullaniciYonetimiController.cs`, `Infrastructure/Kimlik/HesapYonetimi.cs` |
| Claim fabrikası (`birim_id`) | `Infrastructure/Kimlik/KullaniciClaimFabrikasi.cs` |
| Veritabanı hazırlığı, örnek hesaplar | `Infrastructure/Data/VeritabaniHazirlayici.cs` |
| Başvuru denetim izi | `Infrastructure/Services/BasvuruDenetimi.cs`, `Core/Interfaces/IBasvuruDenetimi.cs` |
| Migration'lar: KimlikBaslangic, HesapYonetimi | `Infrastructure/Data/Migrations/` |
| Docker, CI | `Dockerfile`, `docker-compose.yml`, `.github/workflows/ci.yml` |
| Testler | `KimlikTestleri`, `GuvenlikTestleri` (CSRF, başlıklar, 429, erişim), `HesapYonetimiTestleri`, `VeritabaniTestleri` |

**Kişi 2 — Süleyman Aydoğdu (vatandaş ekranları)**

| Konu | Dosya |
|---|---|
| Ana sayfa | `Views/Home/Index.cshtml`, `wwwroot/css/anasayfa.css` |
| Ortak düzen, menü | `Views/Shared/_Layout.cshtml`, `_GirisDurumu.cshtml` |
| 4 adımlı başvuru formu | `Views/Basvuru/Olustur.cshtml`, `wwwroot/js/portal.js:19-216` |
| Leaflet harita | `portal.js:218-270` (`haritayiKur`; Batman sınırı dışına çıkılmaz, işaretçi sürüklenir, klavyeyle de çalışır) |
| Takip ekranı, Başvurularım, Detay, Sorgu | `Views/Basvuru/Basarili.cshtml`, `Basvurularim.cshtml`, `Detay.cshtml`, `Sorgula.cshtml` |
| Ekran modelleri | `src/BelediyeBasvuru.Web/Models/BasvuruModelleri.cs` |
| Vatandaş controller action'ları | `BasvuruController.cs` (Olustur, Basarili, Basvurularim, Detay, Sorgula) |
| Stil | `wwwroot/css/portal.css` |
| Testler | `BasvuruPortaliTestleri` (form, harita, doğrulama, sorgu bölümleri) |

**Kişi 3 — M. Ahmet Cihan (iş kuralları ve başvuru servisi)**

| Konu | Dosya |
|---|---|
| Durum enum'u ve geçiş tablosu | `Core/Enums/BasvuruDurumu.cs`, `BasvuruGecisKurallari.cs` |
| Başvuru doğrulama (sunucu) | `Core/Enums/BasvuruDogrulamaKurallari.cs` (sınırlar, Batman koordinatı, T.C. algoritması) |
| Takip kuralları | `Core/Enums/BasvuruTakipKurallari.cs` (takip no biçimi, telefon son 4, sahiplik, sayfalama) |
| Atama kuralları | `Core/Enums/BasvuruAtamaKurallari.cs` (birim yetkisi, işlem notu, iş yüküne göre personel seçimi — %100'de bağlanacak) |
| Servis sözleşmesi ve DTO'lar | `Core/Interfaces/IBasvuruService.cs`, `Core/DTOs/BasvuruDtos.cs` |
| Gerçek EF Core servisi | `Infrastructure/Services/BasvuruService.cs` |
| Bellek içi test servisi | `Infrastructure/Services/MockBasvuruService.cs` |
| Testler | `BasvuruGecisVeServisTestleri`, `BasvuruDogrulamaTestleri`, `BasvuruAtamaTestleri`, `BasvuruTakipTestleri`, `BasvuruServisiTestleri` |

**Kişi 4 — Yusuf Demir (veritabanı, dosya, personel ekranı)**

| Konu | Dosya |
|---|---|
| Varlıklar | `Core/Entities/Basvuru.cs`, `Birim.cs`, `Kullanici.cs` |
| Tablo yapılandırmaları | `Infrastructure/Data/Configurations/*` |
| Migration: SemaV1, BirimBaslangicVerisi, BasvuruDurumEszamanlilik | `Infrastructure/Data/Migrations/` |
| Başlangıç verisi (birim, kategori, mahalle) | `Core/Sabitler/BaslangicVerisi.cs` |
| Güvenli dosya deposu | `Infrastructure/Services/DosyaDepolamaServisi.cs`, `Core/Interfaces/IDosyaDepolamaServisi.cs` |
| Fotoğrafı yetkiyle sunma | `BasvuruController.Fotograf` (`BasvuruController.cs:213`) |
| Personel paneli | `Views/Basvuru/Personel.cshtml`, `portal.js:291-385`, `BasvuruController.Personel/Guncelle` |
| Eşzamanlı güncelleme koruması | `BasvuruConfiguration.cs` (`IsConcurrencyToken`), `BasvuruService.BasvuruDurumGuncelle` |
| Testler | `DosyaDepolamaServisiTestleri`, `BasvuruPortaliTestleri` (personel, fotoğraf, eşzamanlılık) |

**Kişi 5 — Serhat Nas (yönetim paneli, istatistik, test)**

| Konu | Dosya |
|---|---|
| İstatistik servisi (G1–G5) | `Infrastructure/Services/IstatistikServisi.cs`, `Core/Interfaces/IIstatistikServisi.cs` |
| Tasarım için örnek veri | `Infrastructure/Services/SahteIstatistikServisi.cs` |
| Yönetim paneli | `Controllers/YonetimController.cs`, `Views/Yonetim/Index.cshtml` (Chart.js) |
| Gösterge tanımları | `docs/analiz/gostergeler.md` |
| Test belgeleri | `docs/test/test-plani.md`, `kabul-kriterleri.md`, `test-raporu.md`, `kullanici-kabul.md` |
| Testler | `BasvuruAkisTestleri`, `IstatistikServisiTestleri`, `YonetimTestleri` |

---

## 6. Doğrulama ve geçerleme

### 6.1 Otomatik testler: 178 test, 178 geçiyor

| Tür | Ne demek | Örnek |
|---|---|---|
| Birim testi | Tek sınıf, veritabanısız | `BasvuruAkisTestleri`: her geçiş tek tek |
| Entegrasyon testi | Uygulama bellekte gerçekten çalıştırılır (`WebApplicationFactory`), HTTP istekleri atılır | `BasvuruPortaliTestleri`: giriş yap → form gönder → takip no |
| Veritabanı testi | Gerçek SQL Server'a migration uygulanır | `VeritabaniTestleri`, `BasvuruServisiTestleri.SqlServer_...` |
| Güvenlik testi | CSRF'siz POST 400, başlıklar var, 429 | `GuvenlikTestleri` |

| Test sınıfı | Adet |
|---|---|
| BasvuruPortaliTestleri | 47 |
| BasvuruDogrulamaTestleri | 19 |
| BasvuruGecisVeServisTestleri | 19 |
| ErisimKurallariTestleri | 17 |
| BasvuruAkisTestleri | 14 |
| KimlikTestleri | 11 |
| BasvuruServisiTestleri | 10 |
| BasvuruAtamaTestleri | 9 |
| BasvuruTakipTestleri | 9 |
| CsrfVeBaslikTestleri | 5 |
| DosyaDepolamaServisiTestleri | 5 |
| SahteIstatistikServisiTestleri | 4 |
| IstatistikServisiTestleri | 2 |
| VeritabaniTestleri | 2 |
| Diğer (iskelet, hesap yönetimi, istek sınırı, politika, yönetim paneli) | 5 |
| **Toplam** | **178** |

Çalıştırma:
```powershell
$env:ConnectionStrings__Default="Server=(localdb)\mssqllocaldb;Trusted_Connection=True;TrustServerCertificate=True"
dotnet test
```
Bağlantı verilmezse SQL Server testleri **atlanır** (SkippableFact), CI'da ise SQL Server konteyneriyle zorunlu
çalışır.

### 6.2 Elle yapılan uçtan uca deneme (5 Aralık)

1. Vatandaş girişi → başvuru oluşturuldu → takip no `BLD-2026-000001-1`.
2. Uygulama kapatılıp açıldı → başvuru hâlâ "Başvurularım"da (kalıcı).
3. Personel girişi → yalnız kendi biriminin kaydı görünüyor → "İşlemde" yapıldı, not yazıldı.
4. Girişsiz sorgu: yanlış telefon → "Bilgiler eşleşmedi"; doğru telefon → güncel durum ve zaman çizelgesi,
   personel notu görünmüyor.
5. 375 px genişlikte (telefon) 5 sayfada yatay kayma yok.

### 6.3 İnceleme sırasında bulunan ve düzeltilen hatalar

Kod incelemesinde (PR #75, #76) gerçek hatalar bulundu ve testle birlikte düzeltildi:

| Hata | Belirti | Düzeltme |
|---|---|---|
| Adres taşması | 500 karakterlik adres SQL Server'da kaydı çökertiyordu (SQLite testleri yakalamıyordu) | Sınır 480, gerçek SQL Server testi eklendi |
| Yarım kayıt | Takip no adımında hata olursa `TMP-...` kayıt kalıyordu | Tek transaction |
| Sahiplik | Sahiplik T.C. ile yapılıyordu ama tabloda T.C. yok → Başvurularım hep boş | `KullaniciId` ile |
| Sahte geçmiş | Durum geçmişi uydurma tek satırdı | `DenetimKayitlari`'ndan gerçek geçmiş |
| Not sızıntısı | Girişsiz sorguda personel notu görünebiliyordu | Gizlendi (FR-22) |
| Yetki | Vatandaş personel işlemine yetkili sayılıyordu | Reddedildi, testli |
| Eşzamanlılık | İki personel birbirinin işlemini ezebiliyordu | İyimser kilitleme |

---

## 7. Kurulum ve bakım

### 7.1 Docker ile (her işletim sistemi)

```powershell
docker compose up --build      # http://localhost:8080
```
İki konteyner: `db` (SQL Server 2022, sağlık kontrolü geçmeden web başlamaz) ve `web`. Açılışta migration'lar
uygulanır. Örnek hesap parolaları `.env` dosyasından verilir (`.env.ornek` örneği), depoda yoktur.
Ayrıntı: `docs/kilavuz/kurulum-bakim.md`, `BASLANGIC.md`.

### 7.2 Windows'ta .NET SDK + LocalDB ile

```powershell
dotnet run --project src/BelediyeBasvuru.Web
```

### 7.3 Sürekli entegrasyon (`.github/workflows/ci.yml`)

Her PR'da: derle (Release) → **eksik migration kontrolü** (model değişip migration unutulursa kırmızı) →
SQL Server 2022 konteyneriyle tüm testler → `docker compose up` ile temiz kurulum → ana sayfa, CSS ve
fotoğraf açılıyor mu → ayrı veritabanına yedekten geri yükleme provası.

### 7.4 Bakım

- Yeni tablo/sütun: entity + configuration → `dotnet ef migrations add Ad` → PR (CI eksik migration'ı yakalar).
- Yeni kategori/birim: `Core/Sabitler/BaslangicVerisi.cs` + başlangıç verisi migration'ı.
- İstek sınırları `appsettings.json` → `IstekSiniri:<ad>:Limit` ile kod değişmeden ayarlanır.

---

## 8. %60 durumu ve %100 planı

**%60'ta tamamlanan:** kimlik ve 3 rol; kalıcı başvuru (harita, fotoğraf); otomatik atama; personel paneli;
durum makinesi ve gerekçe kuralları; denetim izi; eşzamanlılık ve çift gönderim koruması; girişsiz sorgu;
Başvurularım/Detay; yönetim paneli G1–G5; kullanıcı yönetimi; Docker ve CI; 178 test.

**%100'e kalan (son teslim 21 Aralık):**

| İş | Sorumlu |
|---|---|
| SignalR canlı bildirim (FR-40..42) | Ahmet |
| Personel ekranında başka birime yönlendirme seçeneği (kurallar hazır) | Ahmet, Yusuf |
| İş yüküne göre personel ataması (FR-30 tam hâli) | Ahmet |
| `Konum`'daki mahalle/birim bilgisini ayrı sütunlara taşıma | Yusuf |
| Telefon maskeleme (FR-52), foto yeniden kodlama/EXIF silme (FR-13) | Yusuf |
| G6–G9 ileri göstergeler | Serhat |
| Gerçek kullanıcılarla kabul testi (UAT), SUS anketi | Süleyman, Serhat |
| Kullanıcı kılavuzu, nihai rapor | Buğra, Serhat |

---

## 9. Ek: dosya dizini (özet)

```
BelediyeBasvuru/
├─ src/
│  ├─ BelediyeBasvuru.Core/            iş kuralları, varlıklar, arayüzler (bağımlılıksız)
│  │  ├─ Entities/                     Basvuru, Birim, Kullanici
│  │  ├─ DTOs/BasvuruDtos.cs           ekran ↔ servis veri modelleri
│  │  ├─ Interfaces/                   servis sözleşmeleri (IBasvuruService ...)
│  │  ├─ Enums/                        BasvuruDurumu + *Kurallari (geçiş, doğrulama, takip, atama)
│  │  ├─ Yetki/                        ErisimKurallari, Roller, Politikalar
│  │  └─ Sabitler/BaslangicVerisi.cs   birim, kategori, mahalle
│  ├─ BelediyeBasvuru.Infrastructure/  veritabanı ve servis gerçeklemeleri
│  │  ├─ Data/                         AppDbContext, Configurations, Migrations, VeritabaniHazirlayici
│  │  ├─ Services/                     BasvuruService, BasvuruDenetimi, Dosya..., Istatistik...
│  │  ├─ Kimlik/                       HesapYonetimi, KullaniciClaimFabrikasi
│  │  └─ DependencyInjection.cs        hangi arayüze hangi sınıf
│  └─ BelediyeBasvuru.Web/             MVC uygulaması
│     ├─ Program.cs                    başlangıç + istek hattı
│     ├─ Controllers/                  Basvuru, Hesap, Home, KullaniciYonetimi, Yonetim
│     ├─ Guvenlik/                     Kimlik, istek sınırı, başlıklar, kayıt erişimi
│     ├─ Models/                       form ve sayfa modelleri
│     ├─ Views/                        Razor sayfaları
│     └─ wwwroot/                      css, js/portal.js, img, fonts
├─ tests/BelediyeBasvuru.Tests/        178 xUnit testi
├─ docs/                               analiz, tasarım, test, kılavuz, teslim
├─ Dockerfile, docker-compose.yml      kurulum
└─ .github/workflows/ci.yml            CI
```
