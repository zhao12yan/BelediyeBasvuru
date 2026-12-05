# BelediyeBaşvuru — %60 Sunumu (20 dakika, 5 kişi)

Slayt dosyası: `BelediyeBasvuru-Sunum.pptx` (bu metinden üretildi). Her slaytın altında **konuşmacı notu**
var; PowerPoint'te "Notlar" bölümünde de aynısı durur.

## Süre planı

| Bölüm | Konuşan | Slaytlar | Süre | Saat |
|---|---|---|---|---|
| Açılış, süreç, mimari, güvenlik | Buğra | 1–5 | 4 dk | 0:00–4:00 |
| Vatandaş ekranları | Süleyman | 6–7 | 3 dk | 4:00–7:00 |
| Backend: servis ve iş kuralları | Ahmet | 8–10 | 4 dk | 7:00–11:00 |
| Veritabanı, dosya, personel, eşzamanlılık | Yusuf | 11–13 | 4 dk | 11:00–15:00 |
| Yönetim paneli, test, kalanlar | Serhat | 14–17 | 4 dk | 15:00–19:00 |
| Kapanış ve sorular | Buğra | 18 | 1 dk + soru | 19:00–20:00 |

Canlı demo isteğe bağlı: zaman kalırsa Süleyman 7. slayttan sonra 1 dakikada form → takip no gösterir.
Bağlantı/kurulum sorunu olursa slaytlardaki ekran görüntüleriyle devam edilir.

---

## 1. Kapak — Buğra
**BelediyeBaşvuru** · Batman Belediyesi Vatandaş Talep ve Şikâyet Portalı · %60 Ara Teslim · 7 Aralık 2026
Ekip: Buğra Doğan, Süleyman Aydoğdu, M. Ahmet Cihan, Yusuf Demir, Serhat Nas

> Not: "Merhaba, biz BelediyeBaşvuru ekibiyiz. Bugün %60 sürümümüzü 20 dakikada anlatacağız; her ekip üyesi
> kendi yazdığı bölümü anlatacak."

## 2. Problem ve çözüm — Buğra
- Vatandaş: sorunu fotoğraf + harita konumuyla bildirir, takip numarası alır
- Sistem: kategoriye göre ilgili müdürlüğe **otomatik atar**
- Personel: yalnız kendi biriminin başvurularını işler, her adımı not düşer
- Vatandaş: girişsiz (takip no + telefon son 4) veya "Başvurularım"dan izler
- Yönetici: G1–G5 göstergeleri, kullanıcı ve rol yönetimi

> Not: "ALO 153'e telefonla bildirilen sorunlar kayıt dışı kalıyor ve vatandaş sonucu takip edemiyor. Biz bunu
> uçtan uca izlenebilir hâle getirdik."

## 3. Süreç modeli: artımlı — Buğra
- Evre 0 (19 Eki – 1 Kas): planlama + çözümleme → Kontrol 1
- **Artım 1 (2 Kas – 5 Ara): temel akış → bugün, %60**
- Artım 2 (7 – 21 Ara): bildirim, ileri istatistik, kabul testi → %100
- Her iş: issue → dal → PR → CI yeşil → birleştirme

> Not: "Neden artımlı? Her kontrolde çalışan bir sürüm göstermemiz gerekiyor, beş kişilik ekibiz ve
> gereksinimler baştan belliydi. Altı yaşam döngüsü adımını koruyoruz; gerçekleştirimi iki artıma böldük."

## 4. Mimari: 3 katman — Buğra
Web (MVC, Razor, güvenlik) → Infrastructure (EF Core, servisler) → Core (iş kuralları)
- Bağımlılık hep içe doğru; Core hiçbir kütüphaneye bağlı değil
- Ekranlar servisleri **arayüzle** kullanır, DI hangi sınıfın verileceğine karar verir
- Örnek: önce Mock servis, sonra gerçek veritabanı servisi — ekran kodu hiç değişmedi

> Not: "İş kuralları saf C# olduğu için veritabanısız test edebiliyoruz. Dosya:
> `Infrastructure/DependencyInjection.cs` — tek satır değişti, tüm ekranlar veritabanına geçti."

## 5. Güvenlik — Buğra
- Identity: parola kuralı, 5 hatada 15 dk kilit, 3 rol + politika
- CSRF: tüm POST'larda jeton (global)
- Kayıt düzeyi yetki: sahip / aynı birim / yönetici, yetkisize 404
- İstek sınırı: giriş, başvuru, sorgu → 429
- Rol değişince eski oturum anında düşer; parolalar depoda yok

> Not: "Yetki kuralı tek yerde: `Core/Yetki/ErisimKurallari.cs`. Başkasının kaydına 404 dönüyoruz ki kaydın
> var olup olmadığı bile anlaşılmasın. Şimdi sözü vatandaş ekranları için Süleyman'a bırakıyorum."

## 6. Vatandaş: 4 adımlı başvuru — Süleyman
1. Kategori + başlık + açıklama
2. Mahalle + **harita** (Leaflet, Batman sınırına kilitli) + adres
3. En çok 3 fotoğraf (JPG/PNG/WebP, 5 MB)
4. Telefon + KVKK onayı + özet → **takip numarası**
- Doğrulama hem tarayıcıda hem sunucuda; esas olan sunucu
- Çift tıklamada düğme kilitlenir

> Not: "Harita noktası metin olarak alınıyor; Türkçe ayarda 37.887 sayısı 37887 okunuyordu, bunu
> yakalayıp düzelttik. Dosyalar: `Views/Basvuru/Olustur.cshtml`, `wwwroot/js/portal.js`."

## 7. Takip: sorgu ve Başvurularım — Süleyman
- Girişsiz sorgu: takip no + telefonun son 4 hanesi
- Yanlış bilgide tek tip mesaj: "Bilgiler eşleşmedi"
- Gösterilen: durum + tarihli zaman çizelgesi; **gösterilmeyen**: ad, telefon, açıklama, foto, personel notu (KVKK)
- Başvurularım: yalnız oturum sahibinin kayıtları
- 375 px telefonda yatay kayma yok

> Not: "Sorgu POST ile gidiyor ki telefon haneleri adres çubuğunda ve geçmişte görünmesin. Backend'i
> Ahmet anlatacak."

## 8. Backend: başvurunun yolculuğu — Ahmet
Form → CSRF → istek sınırı → Vatandaş yetkisi → doğrulama → foto kontrolü → **BasvuruService** (doğrula +
transaction + takip no) → denetim "Yeni" → Sistem: "Atandı" → denetim → takip no ekranı
- Sözleşme: `IBasvuruService` · Gerçek servis: `BasvuruService` (EF Core)
- Servis ekrana güvenmez, kendi de doğrular

> Not: "Dosya `Infrastructure/Services/BasvuruService.cs`. Controller tarafı
> `BasvuruController.Olustur`. Servis reddederse yüklenen fotoğraflar siliniyor, yarım iş kalmıyor."

## 9. Durum makinesi — Ahmet
Yeni → Atandı → İşlemde → Çözüldü → Kapatıldı · ret ve itiraz yolları
- Geçiş tablosu tek `switch`: tabloda olmayan geçiş **sunucuda** reddedilir
- Rol kuralı: ilk atama Sistem/Yönetici, işleme alma ve çözme personel, kapatma vatandaş/sistem/yönetici
- Gerekçe zorunlu: yönlendirme, ret, itiraz, çözüm

> Not: "Ekranda düğmeyi gizlemek yetmez; biri isteği elle gönderebilir. Personel ekranındaki seçenekler
> de aynı fonksiyonla süzülüyor. Dosya: `Core/Enums/BasvuruGecisKurallari.cs`."

## 10. Takip numarası, transaction, geçmiş — Ahmet
- `BLD-2026-000123-3`: veritabanı Id'sinden üretilir
- Önce geçici numarayla kaydet → Id al → gerçek numara; **ikisi tek transaction**
- Durum geçmişi `DenetimKayitlari`'ndan: kim, ne zaman, eski → yeni, not
- Sahiplik oturumdaki kullanıcı Id'siyle (incelemede T.C.'den düzeltildi)

> Not: "Arada hata olursa yarım kayıt kalmıyor. Veritabanını Yusuf anlatacak."

## 11. Veritabanı — Yusuf
- SQL Server, EF Core **Code First**, 5 migration
- Tablolar: Identity (AspNetUsers + AdSoyad, BirimId, PasifMi), Birimler (5 müdürlük), Basvurular, DenetimKayitlari
- `TakipNo` benzersiz indeks; alan uzunlukları SQL Server'da gerçekten test ediliyor
- Bilinçli ödün: mahalle ve birim şimdilik `Konum` sütununda kodlu, %100'de ayrı sütun

> Not: "SQLite testleri sütun uzunluğunu denetlemiyor; 500 karakterlik adres SQL Server'da kaydı
> çökertiyordu, gerçek SQL Server testiyle yakaladık."

## 12. Güvenli fotoğraf deposu — Yusuf
- Dosya imzası kontrolü (adı .png olan betik reddedilir), 5 MB, 3 adet
- Rastgele GUID ad, `wwwroot` **dışında** saklanır
- Fotoğrafı görmek için önce yetki kontrolü, sonra akış; önbelleğe alınmaz
- `../` ile klasör dışına çıkma engelli

> Not: "Dosya: `Infrastructure/Services/DosyaDepolamaServisi.cs`. İstemci dosya yolunu hiç görmüyor, yalnız
> sıra numarası gönderiyor."

## 13. Personel paneli ve eşzamanlılık — Yusuf
- Personel yalnız kendi birimi; başka birim → 403
- Detay, fotoğraf, geçmiş tek pencerede; yalnız geçerli sonraki durumlar listelenir
- **İki personel aynı anda:** ikincisi "siz incelerken başka biri güncelledi" uyarısı alır
- İyimser kilitleme: görülen durum + `Durum` eşzamanlılık belirteci (`UPDATE ... WHERE Durum = @eski`)

> Not: "Önlem olmasa ikinci personelin 'Reddedildi'si ilkinin 'İşlemde'sini sessizce ezerdi. İstatistik ve
> testleri Serhat anlatacak."

## 14. Yönetim paneli G1–G5 — Serhat
- G1 açık başvuru · G2 bugünkü · G3 durum dağılımı · G4 kategori · G5 son 7 gün
- Gerçek başvurulardan hesaplanıyor; gün Türkiye saatine göre
- Chart.js grafikleri; yalnız Yönetici rolü

> Not: "Dosya `Infrastructure/Services/IstatistikServisi.cs`. Saat dilimini çevirmeseydik gece 3'e kadarki
> başvurular önceki güne sayılırdı."

## 15. Test: 178 / 178 — Serhat
- Birim, entegrasyon (uygulama bellekte, gerçek HTTP), gerçek SQL Server, güvenlik testleri
- Her PR'da GitHub Actions: derleme, eksik migration kontrolü, SQL Server ile testler, Docker kurulumu
- Elle uçtan uca: başvuru → yeniden başlatma → kayıt duruyor → personel işledi → sorguda güncel

> Not: "CSRF'siz istek 400, başka birimin fotoğrafı engelli, eşzamanlı güncelleme reddediliyor — hepsi testli."

## 16. İncelemede yakalanan hatalar — Serhat
- SQL Server'da adres taşması → sınır + gerçek SQL testi
- Yarım kayıt → tek transaction
- Başvurularım boş geliyordu (T.C. ile sahiplik) → kullanıcı Id'si
- Girişsiz sorguda personel notu → gizlendi
- İki personel birbirini eziyordu → iyimser kilitleme

> Not: "Kod incelemesi ve testler sayesinde bunları teslimden önce bulduk."

## 17. %60 tamam, %100 planı — Serhat
**Tamam:** kimlik ve roller, kalıcı başvuru (harita + foto), otomatik atama, personel paneli, durum makinesi,
denetim izi, eşzamanlılık, sorgu, Başvurularım, G1–G5, Docker + CI, 178 test
**21 Aralık'a:** SignalR bildirim · başka birime yönlendirme ekranı · iş yüküne göre personel ·
telefon maskeleme · G6–G9 · gerçek kullanıcı kabul testi · kılavuzlar

> Not: "Eksiklerimizi biliyoruz ve sahipleri belli."

## 18. Teşekkürler — Buğra
Sorularınız? · Depo: github.com/zhao12yan/BelediyeBasvuru · Kurulum: `docker compose up --build`

> Not: "Sorulara her ekip üyesi kendi bölümü için cevap verecek."
