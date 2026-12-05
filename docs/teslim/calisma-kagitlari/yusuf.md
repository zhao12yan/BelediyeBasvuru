# Yusuf Demir · 7 Aralık 2026 · %60 ara teslim provası

## 1. Rolüm

Başvurunun SQL Server’da nasıl saklandığını, fotoğraflarına kimin erişebildiğini ve aynı kaydı açan iki personelin birbirinin durum güncellemesini ezmesini nasıl önlediğimizi ben anlatıyorum.

## 2. Yaptığım işler ve kullanıcıya faydası

| Çalıştığım konu | Kullanıcıya faydası | Açacağım kod |
|---|---|---|
| Başvuru ve birim şeması | Kalıcı başvuruyu takip numarasıyla tek kayda bağlayabiliyoruz. | `src/BelediyeBasvuru.Infrastructure/Data/Configurations/BasvuruConfiguration.cs:20` |
| Migration ve başlangıç verisi | Yeni kurulumda formda seçilen kategorinin karşılığı olan müdürlük hazır geliyor. | `src/BelediyeBasvuru.Infrastructure/Data/Migrations/20261204230346_BirimBaslangicVerisi.cs:15` |
| Fotoğraf deposu | Personel bildirimin fotoğrafını inceleyebiliyor. Dosya web kökü dışında ve kayıt yetkisiyle açılıyor. | `src/BelediyeBasvuru.Infrastructure/Services/DosyaDepolamaServisi.cs:16`, `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:213` |
| Personel iş ekranı | Birim çalışanı kendi işlerini, fotoğrafları, geçmişi ve seçebileceği sonraki durumları birlikte görüyor. | `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:265`, `src/BelediyeBasvuru.Web/Views/Basvuru/Personel.cshtml:71` |
| Durum çakışması | İkinci personel güncel durumu görüp kararını tekrar verebiliyor. | `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:136` |

Git’te şema için `936fecb`, dosya deposu ve testleri için `874d780` benim kullanıcı adımla kayıtlı. Başlangıç verisi ve fotoğraf entegrasyonu `7d99aba`, eşzamanlılık değişikliği `2ff64ca` ile K4 çalışması olarak kaydedilmiş. Bu iki commit’in yazarı Buğra. Personel ekranını anlatırken Süleyman’ın portal tasarımını ve Ahmet’in geçiş kurallarını da kullandığımızı belirtiyorum.

## 3. Koddan üç kısa parça

**Takip numarasının tekilliği** · `src/BelediyeBasvuru.Infrastructure/Data/Configurations/BasvuruConfiguration.cs:20`

```csharp
        builder.HasIndex(b => b.TakipNo)
            .IsUnique();
```

1. İlk satırda EF modelinde takip numarası için indeks tanımlıyorum.
2. İkinci satır indeksi benzersiz yapıyor. Aynı numarayla ikinci kaydı SQL Server da reddediyor.

**Dosya okunurken boyut sınırı** · `src/BelediyeBasvuru.Infrastructure/Services/DosyaDepolamaServisi.cs:54`

```csharp
            if (memoryStream.Length + okunan > MaksimumBoyut)
                throw new InvalidOperationException("Dosya boyutu 5 MB sınırını aşıyor.");
```

1. Bellekte biriken baytlara son okuduğum bloğun uzunluğunu ekleyip sınırla karşılaştırıyorum.
2. Toplam sınırı aşarsa o bloğu yazmadan yüklemeyi durduruyorum.

**Eski ekranın fark edilmesi** · `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:136`

```csharp
        if (dto.BeklenenDurum.HasValue && dto.BeklenenDurum.Value != mevcutDto.Durum)
            return IslemSonucu.Hata(EszamanliGuncellemeMesaji);
```

1. İstek beklenen bir durum taşıyorsa ekranda görülen değerle kaydın şimdiki durumunu karşılaştırıyorum.
2. Değişmişse geçişi uygulamadan hata sonucu dönüyorum. Bu kontrolden sonra yaşanabilecek yarış için ayrıca EF belirteci var.

## 4. Bir başvurunun yolculuğu

1. Bozuk kaldırım örneğinde vatandaş formdan Fen İşleri kategorisini seçiyor. Ortak listede bu seçimin hedefi 1 numaralı müdürlük.
2. Fotoğraf eklerse controller sayı ve biçim kontrollerini yapıyor. Depo akışı doğruluyor, dosyayı yıl/ay klasöründe yeni bir adla saklıyor ve göreli yolunu döndürüyor.
3. Ahmet’in servisi başvuruyu ve takip numarasını tek veritabanı işlemi içinde kaydediyor. Başvuru kaydında fotoğrafın göreli yolu bulunuyor. Yeni kayıtla sistemin birime ataması için ayrı denetim olayları yazılıyor.
4. Fen İşleri personeli oturum açınca listede kendi birimine atanan kaydı görüyor. Ayrıntıyı açtığında geçmiş ve fotoğraf aynı pencerede. Fotoğraf isteğinde sunucu kayıt erişimini yeniden denetliyor.
5. İki çalışan kaydı “Birime Atandı” iken açıyor. İlki “İşlemde” seçip kaydediyor. İkincinin eski ekrandan gönderdiği “Reddedildi” işlemi uyarıyla sonuçlanıyor.
6. Personel sayfayı yenileyince güncel duruma göre seçenekleri görüyor. Geçmişte yalnız gerçekleşen geçiş var. Vatandaşın girişsiz sorgusuna personel notu taşınmıyor.

## 5. Sözlü prova

**1. Yeni bir kurulumda tablolar nasıl oluşuyor?**

C# varlıkları ve yapılandırmaları EF Core modelini tanımlıyor. Hazırlık adımında `MigrateAsync` bekleyen migration’ları SQL Server’a sırasıyla uyguluyor. `src/BelediyeBasvuru.Infrastructure/Data/VeritabaniHazirlayici.cs:38`

**2. Beş migration hangi ihtiyacı karşılıyor?**

Sırasıyla kimlik başlangıcı, hesap yönetimi, başvuru ve birim şeması, birim başlangıç verisi ve durum eşzamanlılığı geliyor. Son adım mevcut sütunun EF’de nasıl kullanılacağını değiştiriyor. Bu yüzden onun `Up` ve `Down` gövdeleri boş. `src/BelediyeBasvuru.Infrastructure/Data/Migrations/20261205120333_BasvuruDurumEszamanlilik.cs:8`

**3. Birim silinirse personele ne olur?**

Bir personelin birime bağlantısı `BirimId` dış anahtarıyla kuruluyor. Bağlı personel varken `Restrict` bu birimin silinmesini engelliyor. `src/BelediyeBasvuru.Infrastructure/Data/AppDbContext.cs:37`

**4. Çöp konteyneri şikâyeti hangi birime gider?**

Formun kullandığı kategori listesinde Temizlik İşleri kategorisinin hedef birimi 3. Bu kimlik, migration ile kurulan Temizlik İşleri Müdürlüğü satırına karşılık geliyor. `src/BelediyeBasvuru.Core/Sabitler/BaslangicVerisi.cs:35`

**5. Adres sınırını niye gerçek SQL Server’da sınadınız?**

Adresle mahalle ve birim kodları birlikte 500 karakterlik Konum sütununa yazılıyor. Adresi 480 karakterle sınırlayınca kodlara yer kalıyor. Test, izin verilen en uzun adresle hem kaydı hem atamayı gerçek SQL Server’da deniyor. `tests/BelediyeBasvuru.Tests/BasvuruServisiTestleri.cs:235`

**6. Kaç fotoğraf kabul ediyorsunuz, türü nasıl anlıyorsunuz?**

Bir başvuruya en çok üç fotoğraf ekleniyor ve her biri en çok 5 MB olabiliyor. Depoda JPG, PNG ve WebP uzantılarının beklenen içerik türünü ve başlangıç baytlarını kontrol ediyoruz. `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:35` · `src/BelediyeBasvuru.Infrastructure/Services/DosyaDepolamaServisi.cs:67`

**7. Yüklenen dosyaya neden yeni bir ad veriyorsunuz?**

İki vatandaşın aynı adlı dosyaları sunucuda ayrı tutuluyor. Depo ad olarak GUID üretiyor ve dosyayı yıl/ay klasörüne yazıyor. Başvuru servisine deponun köküne göre yolu dönüyor. `src/BelediyeBasvuru.Infrastructure/Services/DosyaDepolamaServisi.cs:89` · `src/BelediyeBasvuru.Infrastructure/Services/DosyaDepolamaServisi.cs:112`

**8. Bir çalışan fotoğrafın bağlantısını başka birime gönderirse ne olur?**

Bağlantı takip numarasını ve fotoğraf sırasını taşıyor. Sunucu kayıt erişimini ve sıra sınırını denetliyor, yetkisiz kayıt için 404 döndürüyor. Başarılı yanıtta önbelleğe almayı kapatıyor. `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:213` · `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:225`

**9. Birim filtresi hangi bilgiden geliyor?**

Controller birimi oturumdaki kullanıcıdan okuyor. Yönetici tüm kayıtları görebilirken personelin listesine yalnız birim kimliği eşleşen başvurular giriyor. Başka birimin kaydına güncelleme gönderilirse ayrıca 403 dönüyor. `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:262` · `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:290`

**10. Personelin açılır listesindeki durumları kim seçiyor?**

Controller her aday durumu başvurunun mevcut durumu ve işlem yapan rolüyle ortak geçiş kuralından geçiriyor. Personel yalnız uygun seçenekleri görüyor ve servis gönderilen geçişi tekrar doğruluyor. `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:354` · `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:139`

**11. Personel ekranı zaten eskimişse nasıl anlıyorsunuz?**

Formda kişinin kaydı açtığında gördüğü durum taşınıyor. Servis bu beklenen durumla güncel durumun farklı olduğunu görünce işlemi uygulamıyor. Başarısız geçişin geçmişe yazılmadığını portal testi de denetliyor. `src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:308` · `tests/BelediyeBasvuru.Tests/BasvuruPortaliTestleri.cs:413`

**12. İki istek eski durum kontrolünü aynı anda geçerse ne olur?**

EF Core, Durum sütununu eşzamanlılık belirteci olarak kullanıyor ve yazarken okuduğu durumu da koşula ekliyor. İlk yazma durumu değiştirince ikinci yazma hiçbir satırı güncelleyemiyor. Servis EF’nin çakışma hatasını kullanıcıya gösterilecek bir sonuca çeviriyor. `src/BelediyeBasvuru.Infrastructure/Data/Configurations/BasvuruConfiguration.cs:59` · `src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:159`

**13. İki isteğin yarıştığını hangi testle gösterebilirsin?**

Servis testinde iki ayrı veritabanı bağlamı aynı kaydı okuyor. İlki kaydettikten sonra ikincisinin yazma girişiminde EF’nin çakışma bildirmesi bekleniyor. `tests/BelediyeBasvuru.Tests/BasvuruServisiTestleri.cs:180`

**14. İmzası geçerli bir fotoğrafın içindeki konum bilgisi siliniyor mu?**

Bu sürümde imza doğrulanınca yüklenen baytları dosyaya kopyalıyoruz. Fotoğrafı yeniden kodlama ve EXIF bilgisini temizleme benim 21 Aralık işlerim arasında. `src/BelediyeBasvuru.Infrastructure/Services/DosyaDepolamaServisi.cs:108` · `docs/teslim/proje-raporu.md:541`

## 6. Terimleri kendi örneğimle hatırlıyorum

| Terim | Ben nasıl açıklarım? | Projeden örneğim |
|---|---|---|
| Migration | Modeldeki bir değişikliği sürüm sırasıyla uygulanabilir hâle getirir. | Birim başlangıç migration’ı beş müdürlük satırını ekler. |
| Seed | Uygulamanın ilk kullanımında gereken ortak başlangıç verisidir. | Fen İşleri’nin kimliği her kurulumda 1. |
| Benzersiz indeks | Bir sütundaki değerin iki kayıtta tekrarlanmasını veritabanı engeller. | Aynı takip numarasıyla iki başvuru açılamaz. |
| Dosya imzası | Biçimi tanımaya yarayan bayt dizisidir. | PNG için ilk sekiz baytı karşılaştırırım. |
| Göreli yol | Depo kökü esas alınarak kaydedilen konumdur. | Yıl/ay ve üretilen dosya adı başvuruya bağlanır. |
| İyimser eşzamanlılık | Kayıt açıkken başkaları da çalışır, değişiklik yazılırken çakışma aranır. | İki kişi “Atandı” okur, yalnız birinin farklı duruma ilk geçişi kaydedilir. |

## 7. %60’ın sınırı ve %100 işlerim

- Konum sütunundaki mahalle ve birim kodlarını ayrı sütunlara taşıyacağım. Yeni alanlara geçerken eski kayıtların okunabilir kalması gerekiyor.
- Fotoğrafı yeniden kodlayıp EXIF bilgisini temizleme ve telefon maskeleme 21 Aralık planımda.
- Ahmet’le başka müdürlüğe yönlendirme seçimini personel ekranına ekleyeceğiz. Mevcut ekran sonraki durumları listelerken “Atandı” seçeneğini dışarıda bırakıyor.
- K100-04’teki eşzamanlılık koruması ve testleri 5 Aralık’a öne alındı. Kapsamlı örnek veri hâlâ bekliyor. 178/178, test raporunda kayıtlı ekip sonucu. (`docs/test/kabul-kriterleri.md:25`, `docs/test/test-raporu.md:15`)

## 8. Ekipte benden önce ve sonra kim var?

- **Süleyman** vatandaşın seçtiği kategoriyi ve yüklediği fotoğrafı formdan iletiyor. Form ve personel paneli ortak kategori/birim kimliklerini kullanıyor.
- **Ahmet** kalıcı başvuru servisini ve geçiş kurallarını sağlıyor. Sunumda takip numarasının üretiminden sonra sözü devralıp tekilliğin veritabanında nasıl korunduğunu gösteriyorum.
- **Buğra** kayıt düzeyinde yetkiyi ve denetim izini sağlıyor. Fotoğrafı sunarken aynı yetki kuralına başvuruyoruz, personel geçmişi de denetim kayıtlarını okuyor.
- **Serhat** test sonuçlarını ve göstergeleri anlatıyor. Ben iki personelin çakışmasını gösterdikten sonra, güncel durumun yönetim panelindeki dağılıma da yansıdığını söyleyerek sözü ona veriyorum.

## 9. Slaytlarım ve süre provam

Sunum planındaki dört dakikam 11:00–15:00. Aşağıdaki slayt içi süreleri prova için paylaştırdım. (`docs/teslim/sunum.md:13`)

| Slayt | Prova zamanı | Ağzımdan çıkacak ana cümle |
|---|---|---|
| 11 · Veritabanı | 11:00–12:20 | “Ahmet takip numarasını üretti. Ben aynı numaranın iki kayda yazılamadığını indeks üzerinden göstereyim.” |
| 12 · Fotoğraf | 12:20–13:30 | “Personel ikinci fotoğrafa bastığında sunucuya sıra numarası gidiyor. Dosyayı açmadan önce başvuruya erişim hakkını kontrol ediyoruz.” |
| 13 · Personel ve eşzamanlılık | 13:30–15:00 | “İkimiz aynı başvuruyu açtık. Ben işleme aldım. Senin eski ekrandaki ret kararın uyarıyla duruyor. Şimdi Serhat bu akışı nasıl test ettiğimizi anlatacak.” |

## 10. Sunum öncesi son tekrarım

- Beş migration’ın sırasını, sonuncunun boş gövdesinin nedenini açıklayabilirim.
- Beş müdürlüğün sabit kimliği var. Konteyner örneğinde Temizlik İşleri 3.
- Takip numarası tekilliğini SQL indeksi korur.
- 480 karakter adres ile 500 karakter Konum sütunu arasındaki payı açıklayabilirim.
- Üç fotoğraf, her biri en çok 5 MB. Uzantı, içerik türü ve imza kontrol edilir.
- Fotoğraflar web kökü dışında. Ekrana kayıt numarası ve sırayla açılan bağlantı gider.
- Fotoğraf erişiminde yetkisize 404, başka birim adına durum güncellemede 403 verilir.
- Eski ekranı beklenen durumla, okuma-yazma yarışını EF belirteciyle yakalarız.
- 15:00’te sözü Serhat’a veririm. EXIF temizliği, ayrı sütunlar ve yönlendirme ekranı sorulursa %100 planını anlatırım.
