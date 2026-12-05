# Süleyman Aydoğdu — Vatandaş portalı

7 Aralık 2026 · %60 ara teslim · Kişi 2 · Kod sürümü `880dee5`

## 1. Rolüm bir cümlede

Vatandaşın bir sorunu haritada tarif edip başvuruya dönüştürmesini ve sonrasında kaydını iki farklı yoldan takip etmesini sağlayan ekranların tasarımından sorumluyum.

## 2. Yaptığım işler ve vatandaşa faydası

| Çalışmam | Vatandaş ne kazanıyor? | Kodda nerede? |
|---|---|---|
| Dört adımlı form | Ayrıntı, konum, fotoğraf ve onayı sırayla tamamlıyor. | `src/BelediyeBasvuru.Web/Views/Basvuru/Olustur.cshtml:72`, `src/BelediyeBasvuru.Web/wwwroot/js/portal.js:91` |
| Leaflet konum seçimi | Bir mahalle seçip sorunun tam yerini işaretleyebiliyor. | `src/BelediyeBasvuru.Web/wwwroot/js/portal.js:218` |
| Fotoğraf önizleme ve özet | Göndermeden önce yanlış fotoğrafı çıkarıp başlık ve açıklamayı okuyabiliyor. | `src/BelediyeBasvuru.Web/wwwroot/js/portal.js:165`, `src/BelediyeBasvuru.Web/wwwroot/js/portal.js:203` |
| Başvurularım ve ayrıntı | Oturum açınca kendi kayıtlarının durumunu görüyor ve ilgili kaydı açıyor. | `src/BelediyeBasvuru.Web/Views/Basvuru/Basvurularim.cshtml:34`, `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:197` |
| Girişsiz sorgu | Takip numarası ve telefonun son dört hanesiyle güncel durumu öğreniyor. | `src/BelediyeBasvuru.Web/Views/Basvuru/Sorgula.cshtml:40` |
| Portal CSS ve JS | Dar ekranda harita küçülüyor, adım göstergesi ilerlemeyi izlenebilir kılıyor. | `src/BelediyeBasvuru.Web/wwwroot/css/portal.css:269`, `src/BelediyeBasvuru.Web/wwwroot/js/portal.js:103` |

Git geçmişinde ilk HTML prototipim `de5e907` ile yer alıyor. Tasarımımın Razor ve JavaScript’e aktarımı `45c6607`, harita ve Başvurularım entegrasyonu `939f8c1` ile kaydedildi. Bu son iki commit’in yazarı Buğra, commit açıklamalarında tasarım ve modül sorumluluğu bana ait.

## 3. Koddan üç kısa parça

**Haritada seçtiğim noktayı forma nasıl geçiriyorum?** `src/BelediyeBasvuru.Web/wwwroot/js/portal.js:241`

```javascript
            isaret.setLatLng(ll).addTo(harita);
            enlemGirdisi.value = ll.lat.toFixed(6);
            boylamGirdisi.value = ll.lng.toFixed(6);
```

- 241’de sınır denetiminden geçen noktayı işaretçiyle gösteriyorum.
- 242’de enlemi altı ondalık basamaklı metin olarak gizli alana yazıyorum.
- 243’te boylamı aynı biçimde yazıyorum. Böylece iki değer de form gönderimine katılıyor.

**Kullanıcı gönderdikten sonra ne görüyor?** `src/BelediyeBasvuru.Web/wwwroot/js/portal.js:79`

```javascript
            const gonder = el('gonder-dugmesi');
            gonder.disabled = true;
            gonder.textContent = 'Gönderiliyor…';
```

- 79’da gönderme düğmesini buluyorum.
- 80’de ikinci tıklamayı önlemek için düğmeyi devre dışı bırakıyorum.
- 81’de isteğin sürdüğünü düğmenin metninde bildiriyorum.

**Yanlış sorguda hangi mesaj dönüyor?** `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:247`

```csharp
        if (!eslesti)
            return View(new SorguSayfasi(form, null, "Bilgiler eşleşmedi."));
```

- 247’de kayıt ve son dört hane eşleşmediğinde bu dala giriliyor.
- 248’de sonuç alanı boş bırakılıyor. Böylece sorgulayan kişi hangi bilginin yanlış olduğunu yanıttan öğrenemiyor.

## 4. Vatandaşın yolculuğunu nasıl gösteririm?

1. Vatandaş oturumuyla **Yeni Başvuru**’yu açarım. Örnek sorun olarak “Park lambası yanmıyor” başlığını kullanır, kategori seçer ve ekibin yerinde anlayabileceği bir açıklama girerim.
2. Mahalle seçip haritaya tıklarım. Nokta seçmezsem sistem mahalle merkezini kullanır. İkinci adımda adres tarifi ve telefon alanını gösteririm.
3. Fotoğraf adımında istersem bir görsel seçer, önizlemesini gösterir ve kaldırırım. Fotoğraf eklemeden de ilerleyebilirim.
4. Son adımda telefon dahil özeti okur, KVKK onayını verip gönderirim. Başarı ekranında sunucunun döndürdüğü takip numarasını gösteririm.
5. **Başvurularım** ekranında aynı kaydın kartını açarım. Ayrıntıda fotoğrafları ve durum geçmişini gösteririm.
6. Oturumu kapatıp **Başvuru Sorgula**’yı açarım. Önce geçerli biçimde fakat yanlış son dört haneyle ortak hata mesajını, ardından doğru eşleşmeyle durum ve tarihleri gösteririm. Demo boyunca yalnızca test verisi kullanırım.

## 5. Sözlü prova

**1. Dört adımda dört ayrı kayıt mı oluşuyor?**

Hayır. Dört alan grubu tek bir form içindedir ve son düğme dosyalarla birlikte bir POST isteği gönderir. `src/BelediyeBasvuru.Web/Views/Basvuru/Olustur.cshtml:72`

**2. Telefonu hangi adımda giriyorum?**

Çalışan ekranda telefonu mahalle ve adresle birlikte ikinci adımda giriyorum. Son adımda telefon özette tekrar görünür ve KVKK onayını orada veririm. `src/BelediyeBasvuru.Web/Views/Basvuru/Olustur.cshtml:150`, `src/BelediyeBasvuru.Web/wwwroot/js/portal.js:210`

**3. Geçersiz başlığı vatandaş ne zaman fark eder?**

İleri giderken kategori, 5–120 karakterlik başlık ve 20–2000 karakterlik açıklama kontrol edilir. Sunucuda form modelindeki kurallar da uygulanır, böylece tarayıcı denetimi atlandığında doğrulama sürer. `src/BelediyeBasvuru.Web/wwwroot/js/portal.js:112`, `src/BelediyeBasvuru.Web/Models/BasvuruModelleri.cs:23`

**4. Harita Batman sınırını nasıl tanımlıyor?**

Uygulama güneybatı ve kuzeydoğu koordinatlarıyla bir dikdörtgen oluşturuyor. Seçilen noktanın bu kutunun içinde olması gerekiyor ve sunucu aynı sınırı yeniden denetliyor. `src/BelediyeBasvuru.Web/wwwroot/js/portal.js:221`, `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:340`

**5. Harita yüklenmezse ne olur?**

Leaflet bulunamadığında harita kurulumu sonlanır. Mahalle seçimi kullanılabilir ve iki koordinat boşsa sunucu kayda mahallenin merkezini yazar. `src/BelediyeBasvuru.Web/wwwroot/js/portal.js:219`, `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:129`

**6. Ondalık ayracı niçin önemli?**

Tarayıcıdan gelen noktalı bir koordinatı Türkçe sayı biçimiyle okumak değeri değiştirebilir. Enlem ve boylamı metin olarak alıyoruz, noktalı ondalık biçimini sunucuda açıkça belirterek ayrıştırıyoruz. `src/BelediyeBasvuru.Web/Models/BasvuruModelleri.cs:41`, `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:338`

**7. Fotoğraf seçerken hangi kontrolleri gösteririm?**

Tarayıcı JPG, PNG ve WebP türlerine, en fazla üç fotoğrafa ve dosya başına 5 MB’a izin verir. Önizleme seçim hatalarını görmeyi sağlar, sunucudaki depolama servisi ise dosya imzasını inceler. `src/BelediyeBasvuru.Web/wwwroot/js/portal.js:138`, `src/BelediyeBasvuru.Infrastructure/Services/DosyaDepolamaServisi.cs:67`

**8. Göndere iki defa basıldığında ne olur?**

İlk gönderimde düğmeyi kilitler ve kullanıcıya işlemin sürdüğünü gösteririm. Sunucu ayrıca aynı vatandaşın iki dakika içinde aynı başlık ve açıklamayla yaptığı önceki kaydı bulursa onun takip numarasına yönlendirir. `src/BelediyeBasvuru.Web/wwwroot/js/portal.js:79`, `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:86`

**9. Başvurularım listesinde kimin kaydı görünür?**

Sunucu oturumdaki kullanıcı kimliğini başvurudaki sahip kimliğiyle karşılaştırır. Ekrana bu liste gelir ve her karttan ilgili kaydın ayrıntısına gidilir. `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:189`, `src/BelediyeBasvuru.Web/Views/Basvuru/Basvurularim.cshtml:48`

**10. Girişsiz sorgu neden POST kullanıyor?**

Son dört telefon hanesini istek gövdesinde gönderiyoruz. Böylece haneler adres çubuğuna, kopyalanan sayfa bağlantısına veya URL’yi kaydeden erişim günlüğüne yazılmıyor. `src/BelediyeBasvuru.Web/Views/Basvuru/Sorgula.cshtml:39`

**11. Bir takip numarasının varlığı yanlış telefonla anlaşılabilir mi?**

Var olan kayıtla yanlış telefon ve bulunmayan kayıt için ekranda aynı “Bilgiler eşleşmedi.” mesajı çıkar. Entegrasyon testi iki yanıtın da bu mesajı içerdiğini denetler. `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:248`, `tests/BelediyeBasvuru.Tests/BasvuruPortaliTestleri.cs:331`

**12. Girişsiz sonuçla oturum sahibinin ayrıntı ekranı arasındaki fark nedir?**

Girişsiz sonuçta kategori, birim, güncel durum ve tarihli zaman çizelgesi gösterilir. Kişisel bilgiler, fotoğraf ve personel notu bu ekranda gösterilmez. Kayıt sahibi ise yetkili ayrıntı ekranından fotoğrafı ve geçmişi görebilir. `src/BelediyeBasvuru.Web/Views/Basvuru/Sorgula.cshtml:75`, `tests/BelediyeBasvuru.Tests/BasvuruPortaliTestleri.cs:662`

**13. Küçük ekranda hangi davranışı kanıtlayabilirim?**

576 piksel ve altındaki ekranlarda harita yüksekliğini 320’den 240 piksele indiriyoruz. 5 Aralık tarihli elle denemede 375 piksel genişlikte beş sayfada yatay taşma görülmediği kaydedildi. `src/BelediyeBasvuru.Web/wwwroot/css/portal.css:268`, `docs/test/test-raporu.md:17`

## 6. Terimleri örnekle hatırlarım

| Terim | Kendi örneğim |
|---|---|
| Razor görünümü | Sunucu, Başvurularım listesindeki her kaydı bir HTML kartına dönüştürür. |
| Leaflet | Haritaya tıkladığım noktayı işaretçiye ve formdaki koordinatlara aktarır. |
| Sınır kutusu | Seçtiğim noktanın enlem ve boylamını dört sınır değeriyle karşılaştırırım. |
| ModelState | Sunucu hatalı mahalle seçimini buraya ekler ve formdaki hata mesajını yeniden gösterir. |
| multipart/form-data | Başlık gibi metin alanlarıyla seçtiğim fotoğrafı aynı form isteğinde taşırım. |
| textContent | Özete yazdığım başlık HTML etiketleri içerse bile metin olarak gösterilir. |
| UAT | Gerçek kullanıcıdan bir başvuru oluşturup sonucunu kendi başına bulmasını ister, takıldığı adımı kaydederim. |

## 7. Sınırlar ve %100 teslimi

- %60’ta 375 piksel kontrolü ve geliştirici provası belgeli. 21 Aralık için Serhat’la gerçek kullanıcı kabul oturumu ve SUS kullanılabilirlik anketi planlıyoruz. Görev olarak başvuru oluşturmayı ve takip sonucunu bulmayı kullanabilirim. `docs/test/kabul-kriterleri.md:26`, `docs/teslim/proje-raporu.md:543`
- Haritanın denetlediği alan dikdörtgendir. İl sınırının her kıvrımını doğruladığını söylemem. Harita kütüphanesi yüklenmediğinde başvuru mahalle merkeziyle tamamlanabilir. `src/BelediyeBasvuru.Web/wwwroot/js/portal.js:216`
- %60’ta vatandaş durumu sorgulayarak öğrenir. SignalR ile canlı bildirim Ahmet’in, fotoğrafta yeniden kodlama ve EXIF temizleme Yusuf’un ikinci artım işleridir. `docs/teslim/proje-raporu.md:537`, `docs/teslim/proje-raporu.md:541`

## 8. Kimden ne alıyorum, kime ne devrediyorum?

| Ekip arkadaşı | Bağlantımız |
|---|---|
| Buğra | Oturum kimliği ve yetki politikalarıyla ekranları doğru kullanıcıya açıyoruz. Sunumda güvenlikten sonra sözü ondan alıyorum. |
| Ahmet | Form verileri başvuru servisine gider. Ekranda gösterdiğim numaranın üretimini, durum geçişlerini ve kaydı Ahmet açıklar. |
| Yusuf | Ben fotoğraf seçimini ve önizlemeyi gösteririm. Dosyanın sunucuda nasıl doğrulanıp saklandığını ve personelin nasıl eriştiğini Yusuf anlatır. |
| Serhat | Geliştirici provasındaki gözlemleri test kanıtlarıyla eşleştiririz. Gerçek kullanıcı kabul testi ve SUS anketini birlikte yürüteceğiz. |

## 9. Slaytlarım, sürem ve söyleyeceklerim

| Zaman | Ekran | Ana cümlem |
|---|---|---|
| 04:00–05:40 | Slayt 6 · Dört adımlı başvuru | “Park lambasının yerini mahalleyle tarif edebiliyorum. Tamir ekibine tam noktayı göstermek istersem haritaya dokunuyorum.” Ardından isteğe bağlı fotoğrafı, özeti ve onayı gösteririm. |
| 05:40–07:00 | Slayt 7 · Takip | “Oturumum açıksa kendi kayıtlarımı listelerim. Girişsiz sorguda takip numarası ve son dört haneyle durumun ne zaman değiştiğini görürüm.” |
| 07:00 | Ahmet’e devir | “Vatandaşın gördüğü takip numarasının nasıl üretildiğini ve başvurunun birime nasıl atandığını Ahmet anlatacak.” |

Slayt 6’da telefon son adımla birlikte özetleniyor. Ekranı gösterirken telefonun ikinci adımda girildiğini, dördüncüde özette kontrol edildiğini söylerim. Üç dakikalık ortak süre sabit, iki slayt arasındaki dağılım prova önerimdir. Zaman ayrılırsa 7. slayttan sonra bir dakikalık form → takip numarası demosu yaparım. `docs/teslim/sunum.md:11`, `docs/teslim/sunum.md:17`

## 10. Son dakika tekrarı

- Bir form, dört adım, son adımda gönderim.
- İlk adımda kategori, başlık 5–120, açıklama 20–2000.
- Telefon ikinci adımda girilir, dördüncüde özette okunur.
- Harita isteğe bağlıdır. Nokta seçilmezse mahalle merkezi kullanılır.
- Koordinatlar noktalı ondalık metindir. Sunucu biçimi ve sınırı denetler.
- Fotoğraf isteğe bağlıdır. En fazla üç JPG, PNG veya WebP, her biri en çok 5 MB.
- Başvurularım oturumdaki kullanıcı kimliğine bağlıdır.
- Girişsiz sorguda iki bilgi, eşleşmezse tek mesaj, eşleşirse sınırlı sonuç.
- Saat 04:00’te Buğra’dan alırım, 07:00’de Ahmet’e devrederim.
