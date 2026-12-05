# Buğra Doğan — Altyapı ve güvenlik
7 Aralık 2026 · %60 sunumu · Kişi 1 · Kod sürümü `880dee5`

## 1. Tek cümlede görevim

Ben kimlik ve erişim kurallarını kurdum, başvurunun kim tarafından değiştirildiğini izlenebilir kıldım ve ekibin parçalarını aynı sürümde derleyip sınayan teslim sürecini hazırladım.

## 2. Yaptıklarım ve ne işe yarıyor

| Ne yaptım? | Ne kazandırıyor? | Kodda nerede? |
|---|---|---|
| Identity girişini üç rolün politikalarına bağladım. | Personel ekranı için birim bilgisi de aranıyor. | AddKimlik, `src/BelediyeBasvuru.Web/Guvenlik/KimlikKurulumu.cs:59` |
| MVC'ye genel form jetonu denetimi ekledim. | Çerezle açılmış oturumdaki veri değiştiren istekler doğrulanıyor. | `src/BelediyeBasvuru.Web/Program.cs:15` |
| Giriş, başvuru ve sorgu için ayrı istek sınırları tanımladım. | Bir IP sınırı aşarsa sistem bekletmeden yanıt verebiliyor. | AddIstekSinirlari, `src/BelediyeBasvuru.Web/Guvenlik/IstekSinirlari.cs:52` |
| Sahip ve birim denetimini ortak kurala taşıdım. | Aynı role sahip iki kişinin görebileceği kayıtları ayırıyoruz. | ErisebilirMi, `src/BelediyeBasvuru.Core/Yetki/ErisimKurallari.cs:37` |
| Başvuru olaylarını denetim tablosuna bağladım. | Aynı başvurunun hangi sırayla değiştiği okunabiliyor. | KaydetAsync ve GecmisAsync, `src/BelediyeBasvuru.Infrastructure/Services/BasvuruDenetimi.cs:24` |
| Servis kayıtlarını, SQL testlerini ve Docker provasını birleştirdim. | Ekip aynı sözleşmeleri kullanıyor ve PR'daki sürüm temiz ortamda sınanıyor. | AddInfrastructure, `src/BelediyeBasvuru.Infrastructure/DependencyInjection.cs:42` ve `.github/workflows/ci.yml:98` |

Git'te kimlik kurulumu `f1c5765`, erişim kuralları `fadfc9c`, başvuru denetim izi `3edb24e` ile izlenebilir. Ahmet'in servis PR'larında (`2b06c4f`, `952275d`) inceleme düzeltmelerine ortak yazar olarak katkı verdim.

## 3. Kodun içinden iki kritik parça

**Vatandaş bir kaydı hangi koşulda görebilir?** Bu dönüşe gelmeden önce giriş, yönetici ve aynı birim personeli kontrolleri yapılır.

`src/BelediyeBasvuru.Core/Yetki/ErisimKurallari.cs:54`

```csharp
        return kullanici.IsInRole(Roller.Vatandas)
               && KullaniciIdAl(kullanici) is { } id
               && kayit.SahipKullaniciId == id;
```

- 54 — Önce kullanıcının vatandaş rolü var mı diye bakıyorum.
- 55 — Oturumdan kimliği okuyorum. Kimlik bulunursa karşılaştırmada kullanmak için ona `id` adını veriyorum.
- 56 — Kaydın sahibi bu kimlikle eşleşirse erişime izin veriyorum. Adres çubuğundaki kayıt numarası sahiplik kanıtı sayılmıyor.

**Tek başvurunun geçmişini nasıl seçiyorum?**

`src/BelediyeBasvuru.Infrastructure/Services/BasvuruDenetimi.cs:43`

```csharp
        var satirlar = await db.Set<DenetimKaydi>()
            .AsNoTracking()
            .Where(d => d.Islem == Islem && d.HedefId == hedef)
            .OrderBy(d => d.Id)
            .Select(d => new { d.ZamanUtc, d.YeniDeger })
            .ToListAsync(iptal);
```

- 43 — Denetim tablosunda bir sorgu başlatıyorum.
- 44 — Bu satırları sadece okuyacağım için EF değişiklik takibini kapatıyorum.
- 45 — Hem işlem türünü hem hedefi süzüyorum. Böylece başka başvuruların ve hesap işlemlerinin olayları dışarıda kalıyor.
- 46 — Olayları kayda giriş sırasıyla diziyorum.
- 47 — Sonraki adımın ihtiyaç duyduğu zaman ile yeni değeri alıyorum.
- 48 — Sorguyu bu noktada çalıştırıyorum. İstek iptal edilirse iptal bilgisi SQL çağrısına da iletiliyor.

## 4. Başvurunun yolculuğunda benim kısmım

1. Vatandaş formu gönderir. Yönlendirme hedefi seçer, istek sınırı uygulanır, oturum okunur ve yetki politikası değerlendirilir. `src/BelediyeBasvuru.Web/Program.cs:51`
2. MVC form jetonunu denetler. Başvuru eylemi geçerli isteği Ahmet'in servisine verir. `src/BelediyeBasvuru.Web/Program.cs:15` ve `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:118`
3. Kayıt oluşunca controller vatandaşın oluşturma olayını, atama gerçekleşince sistemin atama olayını yazar. `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:145` ve `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:159`
4. Personel durumu değiştirdiğinde yeni olay eklenir. Geçmiş isteyen ekran aynı takip numarasının olaylarını sıralı okur. `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:313` ve `src/BelediyeBasvuru.Infrastructure/Services/BasvuruDenetimi.cs:40`

## 5. Hocanın sorabileceği sorular

**1. Program.cs dosyasında senin için en önemli satır hangisi?**

Formların ortak korumasını 15. satırda gösterebilirim. MVC'ye genel filtre koyunca her yeni POST eyleminde bu kuralı yeniden tanımlamamız gerekmiyor. `src/BelediyeBasvuru.Web/Program.cs:15`

**2. Kimlik doğrulama ile yetki denetiminin sırası neden önemli?**

Önce oturumdaki kişinin kim olduğunu çözüyorum. Ardından hedef eylemin politikasını o kişinin rol ve bilgileriyle değerlendiriyorum. `src/BelediyeBasvuru.Web/Program.cs:56`

**3. Birim personeli rolü tek başına yeterli mi?**

Personel politikasında rolün yanında birim bilgisini de istiyorum. Tek bir başvuru açılacağı zaman kaydın birimiyle oturumdaki birimi karşılaştırabiliyorum. `src/BelediyeBasvuru.Web/Guvenlik/KimlikKurulumu.cs:61` ve `src/BelediyeBasvuru.Core/Yetki/ErisimKurallari.cs:49`

**4. İki vatandaş aynı kayıt numarasını yazarsa ne olur?**

Kayıt düzeyi kuralı oturum kimliğini kaydın sahibine karşı deniyor. Sahip eşleşmesini yalnızca birinin geçmesini beklerim. `src/BelediyeBasvuru.Core/Yetki/ErisimKurallari.cs:54`

**5. Giriş ekranını çok defa deneyen biri için ne yaptın?**

Hesap düzeyinde beş başarısız denemede on beş dakika kilit ayarladım. Ayrıca IP başına giriş isteklerini sınırlıyorum, dolayısıyla burada iki farklı sayaç var. `src/BelediyeBasvuru.Web/Guvenlik/KimlikKurulumu.cs:29` ve `src/BelediyeBasvuru.Web/Guvenlik/IstekSinirlari.cs:24`

**6. Rol değişince eski oturum eski yetkisini kullanabilir mi?**

Hesap yönetimi güvenlik damgasını yeniliyor. Doğrulama aralığı sıfır olduğu için uygulama sonraki istekte çerezin eski damgasını fark edebiliyor. `src/BelediyeBasvuru.Infrastructure/Kimlik/HesapYonetimi.cs:80` ve `src/BelediyeBasvuru.Web/Guvenlik/KimlikKurulumu.cs:43`

**7. İstek sınırını geçen kullanıcı bekleme kuyruğuna mı girer?**

Kuyruk kapasitesini sıfır seçtim. Kota bittiğinde kullanıcı 429 alır ve daha sonra tekrar deneyebilir. `src/BelediyeBasvuru.Web/Guvenlik/IstekSinirlari.cs:33` ve `src/BelediyeBasvuru.Web/Guvenlik/IstekSinirlari.cs:59`

**8. Ekran gerçek veritabanı servisini nereden buluyor?**

Controller bir arayüz istiyor. Başlangıç ayarında bu arayüzü istek başına oluşturulan gerçek servise bağladım. `src/BelediyeBasvuru.Infrastructure/DependencyInjection.cs:42`

**9. Neden yalnız güncel durumu saklamakla yetinmedin?**

Güncel durum, önceki işlemi kimin yaptığını açıklamıyor. Denetim satırına zaman, yapan, hedef ve eski-yeni bilgilerini koyuyorum, böylece değişimi sonradan okuyabiliyoruz. `src/BelediyeBasvuru.Infrastructure/Services/BasvuruDenetimi.cs:29`

**10. Şemayı değiştirip migration eklemeyi unutursak nasıl fark edersiniz?**

CI, model ile migration durumunu derlemeden sonra karşılaştırıyor. Bekleyen model değişikliği kontrolü başarısız olursa ekip PR'da sonucu görüyor. `.github/workflows/ci.yml:73`

**11. Docker'da web açılırken SQL hazır değilse ne olur?**

Başlangıç sırasını veritabanının sağlık kontrolüne bağladım. Web hizmeti veritabanının sağlıklı duruma geçmesini bekliyor. `docker-compose.yml:45`

**12. CI yeşilken neden ayrıca kullanıcıyla prova istiyorsunuz?**

CI derleme, test ve temiz kurulum için tekrar edilebilir kanıt veriyor. Bir vatandaşın formda nerede zorlandığını gerçek oturumda gözlemlememiz gerekiyor ve bu oturum hâlâ açık. `docs/test/test-raporu.md:18`

## 6. Bilmem gereken terimler

- **Identity** hesap ve oturum altyapımız. Kilit ve rol ayarlarını burada topluyorum. `src/BelediyeBasvuru.Web/Guvenlik/KimlikKurulumu.cs:29`
- **Claim** oturumdaki bir bilgidir. Personelin birim numarası buna örnek. `src/BelediyeBasvuru.Core/Yetki/ErisimKurallari.cs:88`
- **CSRF** tarayıcının mevcut oturumuyla istenmeyen bir işlem gönderilmesidir. MVC form jetonunu denetler. `src/BelediyeBasvuru.Web/Program.cs:15`
- **DI** bir sınıfın istediği arayüze karşılık gelecek nesnenin dışarıdan verilmesidir. Başvuru arayüzüne EF servisini bağlıyorum. `src/BelediyeBasvuru.Infrastructure/DependencyInjection.cs:42`
- **Denetim izi** bir değişikliğin aktörünü, zamanını ve etkisini kaydeder. Bizde başvuru geçmişi aynı tablodan okunur. `src/BelediyeBasvuru.Infrastructure/Services/BasvuruDenetimi.cs:43`
- **CI** her PR'daki ortak denetimlerin otomatik çalışmasıdır. Bizde gerçek SQL ve Docker provası ayrı işlerdir. `.github/workflows/ci.yml:19`

## 7. Zayıf noktalar ve dürüst cevabım

“Denetim kaydı da başvuruyla aynı transaction içinde mi?” Oluşturma olayı, servis kayıt işlemini bitirdikten sonra controller tarafından yazılıyor. İkisi arasında kesinti olursa geçmiş eksik kalabilir. Olay ile başvuruyu aynı transaction'a almak bir iyileştirme seçeneği. `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:118` ve `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:145`

“Her kurulumda IP sınırı aynı çalışır mı?” Bugünkü kurulum doğrudan bağlantı IP'sini okuyor. Ters vekilli bir dağıtımda hangi vekile güveneceğimizi ayrıca yapılandırmamız gerekir. %100 planında kapsamlı güvenlik doğrulaması, kılavuz ve nihai prova var. `src/BelediyeBasvuru.Web/Guvenlik/IstekSinirlari.cs:52` ve `docs/test/kabul-kriterleri.md:24`

## 8. Hangi soruyu kime bırakırım?

- Vatandaş formundan harita verisinin gönderilmesini Süleyman'a bırakırım.
- Takip numarasıyla transaction arasındaki ilişkiyi Ahmet anlatır.
- SQL şemasını, fotoğraf deposunu ve personel çakışmasını Yusuf gösterir.
- Göstergelerin doğruluğunu ve kabul kanıtını Serhat açıklar.

## 9. Sunumdaki kısmım

**0:00–4:00, slayt 1–5.** 1'de ekibi ve %60 hedefini tanıtırım. 2'de “Vatandaş bildirdiği sorunun hangi aşamada olduğunu görebiliyor” derim. 3'te iki artımı, 4'te Web–Infrastructure–Core ilişkisini anlatırım. 5'te aynı numarayı bilen iki vatandaş örneğiyle kayıt yetkisini açıklar ve sözü Süleyman'a veririm. `docs/teslim/sunum.md:22`

**19:00–20:00, slayt 18.** “Aynı sürüm Docker ile kurulabiliyor. Sorunuz hangi ekrana veya iş kuralına aitse o arkadaşımız kodunu açabilir.” Ardından soruları alırım. `docs/teslim/sunum.md:173`

## 10. Beş dakikalık son tekrar

- Açılış slaytlarım 1–5, kapanışım 18.
- İlk örneğim bir vatandaşın kaydı ile komşusunun kaydı arasındaki fark.
- Kimliği çerezden oku, sonra rolü ve kayıt sahipliğini denetle.
- Personel politikasında rol ve birim bilgisi birlikte aranır.
- Form jetonu, hesap kilidi ve IP kotası üç farklı problemi çözer.
- Denetim satırında hedef, aktör, zaman ve durum değişimi var.
- Gerçek başvuru servisini DI kaydında gösterebilirim.
- CI'da SQL testi, migration kontrolü ve Docker provası var.
- Gerçek kullanıcı oturumu bekliyor. Soruları ilgili arkadaşlarıma devrederim.
