# M. Ahmet Cihan — Başvuru servisi ve iş kuralları

7 Aralık 2026 · Kontrol 2 · %60 sürümü · Kod dayanağı `880dee5`

## 1. Rolüm

Ben vatandaşın formunu kalıcı bir başvuruya dönüştüren servisi ve başvurunun hangi koşullarda atanacağını, durum değiştireceğini ve sorgulanabileceğini belirleyen iş kurallarını geliştirdim.

## 2. Yaptığım iş ve kullanıcıya katkısı

| İşim | Neyi sağlıyor? | Kodda neresi? |
|---|---|---|
| Servis sözleşmesi ve bellek içi uygulama | Ön yüz ekibi, veritabanı hazır olmadan aynı metotlarla formu deneyebildi. | `src/BelediyeBasvuru.Core/Interfaces/IBasvuruService.cs:6` |
| Doğrulama ve gerçek EF Core servisi | Eksik veya tanımsız veriyi kayıt açılmadan geri çeviriyorum. | `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:66` |
| Geçiş ve atama kuralları | İlk atamada birim aranıyor, işi çözen personelin açıklaması gerekiyor. | `src/BelediyeBasvuru.Core/Enums/BasvuruGecisKurallari.cs:55` |
| Takip ve sahiplik | Vatandaş kendi kaydını ayrıntılı, girişsiz ziyaretçi ise sınırlı bilgiyle izleyebiliyor. | `src/BelediyeBasvuru.Core/Enums/BasvuruTakipKurallari.cs:62` |
| Kayıt ve takip numarası | Kalıcı numara üretilemezse geçici numaralı başvuru veritabanında kalmıyor. | `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:99` |

Git geçmişinde ilk sözleşme ve mock #18, durum kuralları #66 (`ed516e2`), gerçek servis #75 (`2b06c4f`), takip ve atama çalışmaları #76 (`952275d`) ile izlenebilir. #75 ve #76’da Buğra ortak yazar. Adres sınırı, transaction, sahiplik ve gerçek denetim geçmişi inceleme sırasında birlikte tamamladığımız düzeltmeler arasında.

## 3. Koddan üç kısa kesit

**Geçişi doğrulamaya giriş** · `src/BelediyeBasvuru.Core/Enums/BasvuruGecisKurallari.cs:47`

```csharp
            if (!GecisIzinliMi(mevcutDurum, dto.HedefDurum))
            {
                return IslemSonucu.Hata($"'{mevcutDurum}' durumundan '{dto.HedefDurum}' durumuna geçiş yasaktır.");
            }
```

47. satırda mevcut durum ile istenen durumu tabloda arıyorum. 48. satır yasak geçiş dalını açıyor. 49. satır iki durumu adlandıran hata sonucunu döndürüyor. 50. satır bu dalı kapatıyor. Örneğin Yeni → Çözüldü isteği rol kontrolüne ulaşamıyor.

**Numarayı kalıcılaştırma** · `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:104`

```csharp
        entity.TakipNo = $"BLD-{entity.OlusturulmaTarihi.Year}-{entity.Id:D6}-{entity.Id % 10}";
        _db.SaveChanges();
```

104. satırda ilk kayıttan dönen Id’yi en az altı basamakla yazıp sonuna aynı Id’nin son rakamını ekliyorum. 105. satır kalıcı numarayı veritabanına yazıyor. İşlem ancak 107. satırdaki `Commit` ile tamamlanıyor.

**Anonim sorgunun ikinci koşulu** · `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:204`

```csharp
        if (kayit is null || !BasvuruTakipKurallari.TelefonSon4HaneDogrula(kayit.Telefon, telefonSon4Hane))
            return null;
```

204. satır kayıt bulunamamasını ve son dört hanenin uyuşmamasını aynı koşulda topluyor. 205. satır iki durumda da boş sonuç döndürüyor. Böylece servisi çağıran taraf hangi bilginin uyuşmadığını öğrenemiyor.

## 4. Bir su kaçağı başvurusunun yolculuğu

1. Vatandaş Süleyman’ın formundan su kaçağı kategorisini ve konumu seçer. Controller mahalleyi ve haritadan gelen noktayı denetler. Batman sınır kutusu kontrolü `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:340` satırında.
2. Controller kısa süre önce aynı vatandaşın aynı metni gönderip göndermediğine bakar. Yeni başvuruda varsa fotoğrafları depolatır, formu DTO olarak servise iletir. `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:88` ve `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:118`
3. Ben serviste alanları ve seçilen kimliklerin tanımlı olduğunu denetlerim. Yeni durumuyla kaydı açar, Id’den takip numarasını üretirim. `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:66` ve `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:104`
4. Controller Yeni olayını kaydeder. Su kaçağı kategorisinin birimi BATUSKİ olduğundan Sistem rolüyle Atandı geçişini ister, başarılıysa ikinci olayı kaydeder. `src/BelediyeBasvuru.Core/Sabitler/BaslangicVerisi.cs:36` ve `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:145`
5. BATUSKİ personeli işlemi kendi panelinde açar. İşlemde adımından sonra “Arızalı bağlantı değiştirildi” açıklamasıyla Çözüldü durumuna geçebilir. `src/BelediyeBasvuru.Core/Enums/BasvuruGecisKurallari.cs:95`
6. Vatandaş takip numarasıyla kendi ayrıntı ekranını veya son dört haneyi de vererek girişsiz sorguyu açar. Girişsiz ekranda tarih ve durum görünür, personelin yazdığı çözüm notu gizli kalır. `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:197` ve `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:250`

## 5. Sözlü sınav provam

**1. Controller gerçek servisi nereden buluyor?**

Controller, Core’daki `IBasvuruService` sözleşmesini ister. Uygulama her istek kapsamında bu sözleşmeyi EF Core kullanan `BasvuruService` ile karşılar. `src/BelediyeBasvuru.Infrastructure/DependencyInjection.cs:42`

**2. Form zaten doğrulandıysa serviste neyi tekrar kontrol ediyorum?**

Başlık kırpıldıktan sonra 5–120, açıklama 20–2000 karakter olmalı ve KVKK onayı bulunmalı. Servis ortak doğrulamayı çağırdıktan sonra kategori ve mahalle kimliklerini tanımlı listelerde de arar, böylece doğrudan servis çağrısı da aynı kurallara uyar. `src/BelediyeBasvuru.Core/Enums/BasvuruDogrulamaKurallari.cs:37` · `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:70`

**3. Adresi neden 480 karakterle sınırladık?**

Adres, mahalle ve birim bilgisiyle birlikte 500 karakterlik Konum sütununa yazılıyor. Ön ek için yer bıraktık ve en uzun adresin atamadan sonra da kaydedilebildiğini gerçek SQL Server testiyle denetledik. `src/BelediyeBasvuru.Core/Enums/BasvuruDogrulamaKurallari.cs:23` · `tests/BelediyeBasvuru.Tests/BasvuruServisiTestleri.cs:220`

**4. Neden iki kez SaveChanges çağrılıyor?**

İlk yazmada geçici numarayla açılan satır veritabanından Id alıyor. İkinci yazmada yıl, biçimlendirilmiş Id ve son rakamdan üretilen kalıcı numara kaydediliyor. Veritabanında ayrıca takip numarasının benzersizliğini sağlayan bir indeks var. `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:101` · `src/BelediyeBasvuru.Infrastructure/Data/Configurations/BasvuruConfiguration.cs:21`

**5. İlk kayıttan sonra hata olursa ne kalır?**

Kalıcı numara yazılmadan veya işlem onaylanmadan hata oluşursa iki yazma birlikte geri alınır. Oluşturma denetimi ve otomatik atama, servis başarıyla döndükten sonra controller’da ayrı adımlardır. Bu nedenle FR-14 kısmen karşılanıyor. `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:99` · `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:145`

**6. Yeni başvuruyu birim personeli doğrudan çözebilir mi?**

Yeni → Çözüldü çiftine tabloda izin verilmez. İlk atamayı geçerli bir hedef birimle sistem veya yönetici yapar, ardından birim personeli başvuruyu işleme alır ve çözebilir. `src/BelediyeBasvuru.Core/Enums/BasvuruGecisKurallari.cs:13` · `src/BelediyeBasvuru.Core/Enums/BasvuruGecisKurallari.cs:55`

**7. Hangi işlemleri gerekçelendirmek gerekiyor?**

Başka birime yönlendirmede, rette, itirazda ve çözümde kural gerekçe arıyor. Personel formu ayrıca işleme alma dahil her güncelleme için 5–1000 karakterlik not istiyor. `src/BelediyeBasvuru.Core/Enums/BasvuruGecisKurallari.cs:79` · `src/BelediyeBasvuru.Web/Models/BasvuruModelleri.cs:98`

**8. En az işi olan personeli bugün otomatik seçiyor muyuz?**

Canlı akış kategorinin birimine atıyor. Yazdığımız seçim kuralı hedef birimdeki aktif personeli açık iş sayısına, eşitlikte personel Id’sine göre sıralıyor. Kişiye atama entegrasyonu %100 hedefi. `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:150` · `src/BelediyeBasvuru.Core/Enums/BasvuruAtamaKurallari.cs:16`

**9. Girişsiz ziyaretçi bir takip numarasını biliyorsa hangi bilgiyi alabilir?**

Sorgunun sonuç verebilmesi için telefonun son dört hanesi de eşleşmeli. Canlı POST işlemi uyuşmazlıkta tek mesaj döner ve eşleşmede durum geçmişini görünüme iletir. Ayrı servis metodum da anonim DTO oluşturur ve personel gerekçesini dışarıda bırakır. `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:243` · `src/BelediyeBasvuru.Core/Enums/BasvuruTakipKurallari.cs:78`

**10. Başvurularım ekranında sahipliği ne belirliyor?**

Identity oturumundaki kullanıcı kimliği başvurunun KullaniciId değeriyle eşleşmeli. Servis metodum kayıt sahibini SQL sorgusunda süzer. Mevcut MVC liste ekranı ise tüm kayıtları servisten alıp aynı sahiplik koşulunu bellekte uygular. `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:219` · `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:188`

**11. Durum geçmişi nasıl oluşturuluyor?**

Servis, ilgili takip numarasının olaylarını denetim kayıtlarından okur. Her olayın yeni durumunu alıp önceki olayın durumuyla eşleştirerek geçmişi oluşturur. İlk olayın önceki durumu boştur. `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:251` · `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:268`

**12. İki personel aynı kaydı açarsa hangisinin yazması korunur?**

Yusuf’un katkısıyla servis, formda görülen durumu güncel değerle karşılaştırıyor. Okuma ile yazma arasında durum değişirse EF Core’un Durum belirteci çakışmayı yakalıyor ve kullanıcıya güncel kaydı yeniden açması söyleniyor. `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:136` · `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:159`

**13. Son rakamı doğru tahmin etmek kimliği doğrular mı?**

Son rakam, Id’nin 10’a bölümünden kalan değerdir ve numarayı bilen herkes tarafından hesaplanabilir. Anonim sorguda ek kontrolü kayıtlı telefondan gelen son dört hane sağlar. `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:104` · `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:204`

**14. Servis ile web katmanında konum kontrolü aynı mı?**

Ortak doğrulama enlem ve boylamı birlikte ister ve verilen çifti yaklaşık Türkiye sınırlarında denetler. Portaldaki konum seçimi ayrıca Batman sınır kutusuyla kısıtlanır. `src/BelediyeBasvuru.Core/Enums/BasvuruDogrulamaKurallari.cs:59` · `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:340`

## 6. Terimleri örnekle açıklamam

| Terim | Kendi örneğimle anlamı |
|---|---|
| DTO | Katmanlar arasında taşıdığım veri paketi. Form başlığını ve kategori kimliğini `BasvuruOlusturDto` ile servise veriyorum. |
| Entity | Veritabanındaki satırı temsil eden nesne. Yeni `Basvuru` satırının Id’si ilk yazmadan sonra belli oluyor. |
| Durum makinesi | Hangi durumdan hangisine geçilebileceğini gösteren kurallar. Örneğin Çözüldü → İşlemde gerekçeli itiraz yolu. |
| Transaction | Birlikte tamamlanan yazma işlemleri. Geçici numaranın kalıcıya dönüşmesini iki yazmayla tek işlemde tamamlıyorum. |
| Benzersiz indeks | Aynı takip numarasıyla ikinci bir satır yazılmasını veritabanı engelliyor. |
| İyimser eşzamanlılık | Personel formu açıkken kaydı kilitlemiyoruz. Yazma anında okunan durum değişmişse güncelleme reddediliyor. |
| Denetim izi | Bir olayın tarihini ve değişimini yeniden okumamı sağlayan geçmiş. Otomatik atamada Yeni → Atandı adımını Sistem rolüyle görebiliyorum. |

## 7. %60 sınırlarım ve %100 hedefi

- **FR-14** için başvuru ve takip numarasının atomikliğini gösterebilirim. Atama veya denetim sonradan başarısız olursa ana kayıt kalabilir. Kalan iş bu adımların tutarlılığını birlikte güvenceye almak. `docs/teslim/proje-raporu.md:114`
- **FR-30** için beş kategorinin birim eşleşmesi çalışıyor. %100’de aktif personelin iş yüküyle seçim kuralının canlı atamaya bağlanması hedefleniyor. `docs/teslim/proje-raporu.md:119`
- Mahalle ve birim şimdilik adresle birlikte saklanıyor. Ayrı sütunlara taşıma Yusuf’un planında. `docs/teslim/proje-raporu.md:540`
- Test raporu 5 Aralık’ta LocalDB ile **178 geçti, 0 kaldı, 0 atlandı** sonucunu kaydediyor. Gerçek kullanıcı oturumu bekleniyor. `docs/test/test-raporu.md:15` · `docs/test/test-raporu.md:18`

## 8. Ekipte kimden ne aldım, kime ne verdim?

| Ekip arkadaşı | Ortak sınırımız |
|---|---|
| Buğra | Identity kullanıcı kimliğini ve denetim servisini kullandım. #75 ve #76 incelemesinde kayıt bütünlüğünü, sahiplik ve geçmiş okumayı birlikte düzelttik. |
| Süleyman | Formdan gelen kategori, mahalle ve konum bilgilerini servis sözleşmesiyle aldım. Ekranına göstereceği takip numarasını ve başvuru durumunu sağladım. |
| Yusuf | Kategori–birim eşlemesini ve veritabanı şemasını kullandım. Durum güncelleme metodum, #77 ile gelen eski ekran ve eşzamanlı yazma kontrollerini de çalıştırıyor. |
| Serhat | Panelinin göstergelerini hesaplaması için gerçek başvuruları servis üzerinden sağladım. Geçiş kuralının eski metot adını koruyarak mevcut testlerinin çalışmasını sürdürdüm. |

## 9. Sunumda dört dakikam

Ortak planda 8–10. slaytlar bana ait, söz bende **07:00–11:00** arasında. Aşağıdaki ara süreler kişisel prova dağılımım. `docs/teslim/sunum.md:12`

| Saat | Slayt | Söyleyeceğim cümle |
|---|---|---|
| 07:00–08:15 | 8 · Başvurunun yolculuğu | “Süleyman’ın formundan gelen su kaçağı kaydını serviste doğruluyorum. Takip numarası oluştuktan sonra sistem kaydı BATUSKİ’ye atıyor.” |
| 08:15–09:35 | 9 · Durum makinesi | “Yeni başvuruyu hemen çözemem. Önce birime atanmalı, personel işleme almalı, ardından çözümü açıklamalı.” |
| 09:35–11:00 | 10 · Takip numarası, transaction, geçmiş | “İlk yazmada Id’yi alıyorum, ikincide takip numarasını tamamlıyorum. İkisini tek işlem koruyor. Geçmişi denetim kayıtlarından okuyoruz. Şimdi Yusuf bu kaydın veritabanında nasıl tutulduğunu gösterecek.” |

## 10. Sunumdan önce kendime hatırlatacaklarım

- Servis sözleşmem `IBasvuruService`, çalışan uygulama `BasvuruService`.
- Başlığı 5–120, açıklamayı 20–2000, adresi en fazla 480 karakterle kabul ediyorum.
- İlk yazma Id üretir, ikinci yazma kalıcı takip numarasını kaydeder.
- Transaction sınırı iki yazmayı kapsar, atama ve denetim sonradan gelir.
- Su kaçağı BATUSKİ’ye gider. Kişi seçimi %100’e kalır.
- Ret, çözüm, yeniden yönlendirme ve itirazda gerekçeyi hatırlayacağım.
- Sahiplik için oturum kimliğini, anonim takipte numara ve telefonun son dört hanesini anlatacağım.
- Eski ekran kontrolünü ve Durum belirtecini Yusuf’un katkısıyla ilişkilendireceğim.
- 11:00’de veritabanı ve dosya akışını anlatması için sözü Yusuf’a bırakacağım.
