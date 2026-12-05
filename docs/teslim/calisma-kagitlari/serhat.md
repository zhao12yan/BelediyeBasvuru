# Serhat Nas — Yönetim paneli ve kabul kanıtları
7 Aralık 2026 · %60 sunumu · Kişi 5 · Kod sürümü `880dee5`

## 1. Tek cümlede görevim

Ben yöneticinin başvuru yoğunluğunu ve durum dağılımını görebileceği panelden, göstergelerin doğru sayıldığını sınamaktan ve ekibin %60 kabul kanıtlarını bir araya getirmekten sorumluyum.

## 2. Yaptıklarım ve ne işe yarıyor

| Ne yaptım? | Yönetici veya ekip için faydası | Kodda nerede? |
|---|---|---|
| G1 açık, G2 bugün açılan başvurular için iki ayrı kart hazırladım. | Birikmiş işi ve bugünkü talebi birbirine karıştırmadan görebiliyorum. | OzetGetirAsync, `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:22` ve `src/BelediyeBasvuru.Web/Views/Yonetim/Index.cshtml:25` |
| G3'te durumları, G4'te kategorileri saydırdım. | Hangi aşamada iş biriktiği ve hangi hizmetin talep gördüğü okunuyor. | `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:28` ve `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:33` |
| G5'te Türkiye gününe göre yedi günlük seri çıkardım. | Yönetici boş günleri de içeren aynı uzunlukta bir grafik görüyor. | `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:38` ve `src/BelediyeBasvuru.Web/Views/Yonetim/Index.cshtml:122` |
| Bilinen bir veri kümesinin toplamlarını ve boş listeyi sınadım. | Sayım kuralı değişirse beklenen değerle farkı testte yakalayabiliyoruz. | OzetGetirAsync_GostergeleriGercekKayitlardanHesaplar, `tests/BelediyeBasvuru.Tests/IstatistikServisiTestleri.cs:29` |
| Kabul maddelerini sorumlu ve kanıtla eşledim, sonuçları raporladım. | Bir özellik sorulduğunda hangi kanıtla gösterileceğini bulabiliyorum. | K60-07, `docs/test/kabul-kriterleri.md:16` ve `docs/test/test-raporu.md:14` |

Git'te panel iskeletim `122b681`, kabul ve akış testleri çalışmam `df38f89`. Gerçek G1–G5 bağlantısını taşıyan `66a10e7` K5 görevi olarak kaydedilmiş, commit yazarı Buğra. 178 sayısı bütün ekibin testlerini kapsıyor.

## 3. Kodun içinden iki kritik parça

**Yedi günü nasıl kuruyorum?**

`src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:38`

```csharp
        var trend = Enumerable.Range(0, 7)
            .Select(i => bugun.AddDays(i - 6))
            .Select(g => new GunlukAdet(g, hepsi.Count(b => TurkiyeGunu(b.OlusturmaTarihi) == g)))
            .ToList();
```

- 38 — Sıfırdan başlayan yedi tam sayı üretiyorum. Bunlar henüz tarih değil.
- 39 — İlk sayıyı bugünden altı gün önceye, sonuncuyu bugüne çeviriyorum.
- 40 — Her tarih için o Türkiye gününde oluşturulmuş kayıtları sayıp tarih ve adedi eşliyorum.
- 41 — Sonuçları liste hâline getiriyorum. Başvurusuz gün de sıfırla listede kalıyor.

**Bir testte “yedi günlük trend doğru” demek için neye bakıyorum?**

`tests/BelediyeBasvuru.Tests/IstatistikServisiTestleri.cs:47`

```csharp
        Assert.Equal(2, ozet.KategoriDagilimi[0].Adet);                                  // G4: Fen İşleri
        Assert.Equal(5, ozet.KategoriDagilimi.Count);
        Assert.Equal(7, ozet.HaftalikTrend.Count);                                       // G5
        Assert.Equal(4, ozet.HaftalikTrend.Sum(g => g.Adet));
```

- 47 — Verdiğim örnekte ilk kategorinin iki kayıt içermesi gerekiyor.
- 48 — Kategori listesinde beş satır bekliyorum. Böylece kaydı olmayan kategori de hesaba katılıyor.
- 49 — Trendin tam yedi gün döndüğünü kontrol ediyorum.
- 50 — Günlerin toplamı dört olmalı. Beşinci örnek otuz gün önceye ait, grafiğe girerse bu kontrol bozulur.

## 4. Başvurunun yolculuğunda benim kısmım

1. Başvuru kaydı oluşur veya personel durumunu değiştirir. Panel yönetici tarafından açılınca controller özet ister. `src/BelediyeBasvuru.Web/Controllers/YonetimController.cs:29`
2. İstatistik servisi, başvuru servisine mevcut kayıtları sorar. Gerçek servislerin eşlemesi DI kaydındadır. `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:18` ve `src/BelediyeBasvuru.Infrastructure/DependencyInjection.cs:49`
3. G1–G5 aynı kayıt listesinden hesaplanır. Kartlar ve grafikler için tek özet nesnesi döner. `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:43`
4. Controller özeti Razor görünümüne verir. Görünüm sayıları kartlara, dağılım ve trendleri grafiklere koyar. `src/BelediyeBasvuru.Web/Controllers/YonetimController.cs:35` ve `src/BelediyeBasvuru.Web/Views/Yonetim/Index.cshtml:100`

## 5. Hocanın sorabileceği sorular

**1. Yöneticinin ilk gördüğü iki sayı ne anlatıyor?**

G1 açık iş yükünü, G2 Türkiye'de bugün oluşturulmuş başvuruları gösteriyor. Dün açılmış ve hâlâ işlemde olan bir kayıt G1'e girer, G2'ye girmez. `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:22` ve `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:25`

**2. Çözüldü ama henüz kapatılmadıysa G1'e girer mi?**

G1'de yalnız Yeni, Atandı ve İşlemde durumlarını sayıyorum. Çözüldü olan kaydı G3'te kendi durumunda görürsünüz. `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:14` ve `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:28`

**3. Hiç reddedilmiş kayıt yoksa o durum grafikten kaybolur mu?**

Önce tanımlı durumları dolaşıyorum, sonra her birine kaç kayıt düştüğünü sayıyorum. Bu yüzden Reddedildi satırı sıfırla gelebilir. `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:28`

**4. Kategori adını nereden biliyorsun?**

Başlangıç verisindeki kategorileri kullanıyorum ve kaydı kategori kimliğiyle eşliyorum. Böylece kullanıcıların yazdığı serbest metinden kategori tahmin etmiyorum. `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:33`

**5. Gece yarısından sonra açılan başvuru hangi güne yazılır?**

Önce UTC zamanını Türkiye saatine çeviriyorum, sonra tarih kısmını alıyorum. Örneğin Türkiye'de pazartesi 00.30'da açılan kayıt, UTC'de hâlâ pazar olsa bile pazartesiye sayılır. `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:48`

**6. Cuma hiç başvuru gelmediyse trend altı nokta mı gösterir?**

Önce yedi günü üretiyorum, sonra her günün sayısını buluyorum. Cuma için grafikte sıfır var, diğer günlerin yerleri kaymıyor. `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:38`

**7. Paneli sıradan bir kullanıcı adresi yazarak açabilir mi?**

Controller üzerinde yönetici politikası var. Menüde hangi bağlantıların göründüğünden bağımsız olarak sunucu erişim yetkisini kontrol ediyor. `src/BelediyeBasvuru.Web/Controllers/YonetimController.cs:16`

**8. Kodda sahte servis sınıfı gördüm, rakamlar örnek mi?**

Çalışan sürümde arayüzlerin hangi sınıfa bağlandığını DI kaydından gösterebilirim. İstatistik için IstatistikServisi, kayıtları okumak için EF kullanan BasvuruService seçilmiş. `src/BelediyeBasvuru.Infrastructure/DependencyInjection.cs:42` ve `src/BelediyeBasvuru.Infrastructure/DependencyInjection.cs:49`

**9. Göstergeleri test ederken neden sabit kayıtlar verdin?**

Beş örneğin durumunu, kategorisini ve yaşını ben seçince beklediğim sonuçları elle hesaplayabiliyorum. Böylece hata çıkarsa önce sayım kuralına bakabiliyorum, veritabanı bağlantısını ayrı test ediyoruz. `tests/BelediyeBasvuru.Tests/IstatistikServisiTestleri.cs:32` ve `tests/BelediyeBasvuru.Tests/VeritabaniTestleri.cs:23`

**10. Hiç başvuru yokken paneli nasıl sınadın?**

Servise boş liste verdim. İki özet sayısının sıfır ve trenddeki her günün adedinin sıfır olduğunu kontrol ettim. `tests/BelediyeBasvuru.Tests/IstatistikServisiTestleri.cs:54`

**11. SQL testi bağlantı yokken başarılı görünebilir mi?**

Test yardımcısı bağlantı tanımsızsa normal yerel çalıştırmada testi atlandı olarak işaretliyor. Zorunlu SQL modunda aynı durum test hatası verir, bu yüzden raporda geçen kadar atlanan sayısını da okurum. `tests/BelediyeBasvuru.Tests/VeritabaniTestleri.cs:125`

**12. 178 test geçtiyse kullanıcı kabulü neden açık?**

Otomatik test davranışları beklenen değerlerle karşılaştırıyor. Geliştirici provasında akışı denedik ama gerçek kullanıcının formu yardımsız tamamlayıp tamamlayamadığını henüz kaydetmedik. `docs/test/test-raporu.md:17` ve `docs/test/test-raporu.md:18`

**13. Başvuru sayısı yüz kat artsa ilk nereyi değiştirirdin?**

Şu an kayıtları listeye alıp gösterge başına bellekte sayıyoruz. Çok veri olursa toplamları ve gruplamaları SQL tarafına taşıyıp panele yalnız sonucu döndürmeyi denerdim. `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:18` ve `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:28`

## 6. Bilmem gereken terimler

- **Gösterge** yönetim sorusuna bir ölçümle cevap verir. G1 “kaç açık işimiz var?” sorusunun karşılığıdır. `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:22`
- **Dağılım** kayıtları aynı ölçüte göre gruplar. G3 durum, G4 kategori dağılımıdır. `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:28`
- **Trend** değerin zaman içindeki dizisidir. G5'te her Türkiye günü bir noktadır. `src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:38`
- **Test ikizi** gerçek bağımlılık yerine denetleyebildiğim bir nesnedir. SabitBasvurular testte verdiğim listeyi döndürür. `tests/BelediyeBasvuru.Tests/IstatistikServisiTestleri.cs:14`
- **Kabul kriteri** teslimde hangi davranışın hangi kanıtla gösterileceğini tanımlar. K60-07 gerçek göstergeler ve yönetici yetkisini birlikte arar. `docs/test/kabul-kriterleri.md:16`
- **UAT** gerçek kullanıcının görevi deneyip sonucu ve sorunları kayda geçirmesidir. Bizde bu oturum bekliyor. `docs/test/test-raporu.md:18`

## 7. Zayıf noktalar ve dürüst cevabım

“Panel şu an neyi söyleyemiyor?” Ortalama çözülme süresi, hedef süre ihlali, birim performansı ve yeniden açılma oranı henüz G1–G5 özetinde yok. %100'de bunları G6–G9 olarak eklemek ve SQL testleriyle sınamak benim işim. `docs/test/kabul-kriterleri.md:23`

“Bir gerçek vatandaş denedi mi?” Elde geliştirici provası ve otomatik test var. Süleyman'la gerçek kullanıcı oturumunu yapıp görevde takıldığı adımı, gözlemi ve düzeltme sonucunu kaydedeceğiz. `docs/test/kabul-kriterleri.md:26` ve `docs/test/test-raporu.md:92`

## 8. Hangi soruyu kime bırakırım?

- Yönetici rolünün nasıl verildiğini ve CI'ın nasıl kurulduğunu Buğra anlatır.
- Vatandaşın formdaki deneyimini ve kabul oturumunda izleyeceği yolu Süleyman gösterir.
- Bir durum değişikliğinin hangi kurala göre reddedildiğini Ahmet açıklar.
- Eşzamanlı personel işlemini ve SQL şemasını Yusuf anlatır. Ben o davranışların test sonucunu gösteririm.

## 9. Sunumdaki kısmım

**15:00–19:00, slayt 14–17.** 14'te iki sayıyı bir örnekle ayırırım: “Dün açılmış bir iş bugün hâlâ G1'de olabilir.” 15'te SQL dahil 178 testin geçtiğini ve yeniden başlatma provasını anlatırım. 16'da “Uzun adresin SQL Server'da taşması, aynı kuralı gerçek veritabanında da sınamamız gerektiğini gösterdi” derim. 17'de G6–G9 ve gerçek kullanıcı oturumunu kalan işler olarak söyler, 18 için sözü Buğra'ya veririm. `docs/teslim/sunum.md:141` ve `docs/teslim/sunum.md:165`

## 10. Beş dakikalık son tekrar

- G1 açık iştir. Yeni, Atandı ve İşlemde sayılır.
- G2 bugünkü yeni kayıttır. Esas aldığımız gün Türkiye günüdür.
- G3 durum, G4 kategori, G5 yedi günlük trend.
- Boş bir günde sıfır görünür. Kategoriler başlangıç listesinden gelir.
- Yönetici politikası controller'da, gerçek servis seçimi DI'da.
- Beş örnekten üçü açık, dördü yedi günlük pencerenin içinde.
- Test raporunda 178 geçti, sıfır atlandı. Bu tüm ekibin sonucudur.
- Gerçek kullanıcı oturumu bekliyor. G6–G9 ikinci artımda.
- Slaytlarım 14–17, bitişim 19:00. Son sözü Buğra'ya veririm.
