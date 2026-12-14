# Yusuf Demir · Veri modeli, dosyalar ve personel

/Basvuru/Personel • /Basvuru/Detay

Personelde Fen İşleri kaydını aç. Fotoğrafı, maskeli telefonu ve işlem geçmişini göster. Gerekçeyle Park ve Bahçelere yönlendirince kayıt Fen İşleri listesinden çıkar. Bu denemeyi ana akıştan sonra ayrı kayıtta yap.

## Tabloları nerede tanımladınız?

Identity ve uygulama aynı bağlamdadır. Hizmetin bir birimi, başvurunun kategori, birim ve görevli bağlantıları vardır. Bildirim hem hesaba hem başvuruya bağlıdır.

`src/BelediyeBasvuru.Infrastructure/Data/AppDbContext.cs:30`  ·  `OnModelCreating`

## Yeni şema eski veriyi nasıl koruyor?

Geçiş yeni tabloları oluşturur. Önceki kategori adı eşlenir ve eski konum metninden birim alınır. Eski migration dosyaları yerinde kalır.

`src/BelediyeBasvuru.Infrastructure/Data/Migrations/20261214201216_FinalPortal.cs:170`  ·  `UPDATE b SET`

## Adres ve mahalle nasıl ayrılıyor?

Mahalle kimliği ayrı sütundadır. Eski M önekli kayıtlar taşınır, Konum alanında adres kalır. Enlem ve boylam kendi sayı sütunlarında tutulur.

`src/BelediyeBasvuru.Infrastructure/Data/Migrations/20261214202641_MahalleAlani.cs:14`  ·  `MahalleId`

## Örnek veri her açılışta çoğalır mı?

Başlangıçta migration uygulanır. Hesaplar e-postayla kontrol edilir. Örnek başvurular yalnızca sunum seçeneği açık ve tablo boşken eklenir.

`src/BelediyeBasvuru.Infrastructure/Data/VeritabaniHazirlayici.cs:52`  ·  `SunumVerisi`

## Sahte fotoğraf nasıl reddedilir?

Uzantı, tür, imza ve boyut kontrol edilir. Görüntü açılır, yönü uygulanır, üst veriler atılarak yeniden kodlanır. Sınır üç dosya ve dosya başına 5 MB.

`src/BelediyeBasvuru.Infrastructure/Services/DosyaDepolamaServisi.cs:95`  ·  `Image.Identify`

## Dosya adresini bilen fotoğrafı açabilir mi?

Fotoğraflar wwwroot dışında GUID ile saklanır. Sunucu takip numarası ve sıra üzerinden sahiplik veya birim kontrolü yapar. Dosya yolunu kullanıcı belirlemez.

`src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:219`  ·  `Fotograf(string`

## İki personel aynı anda kaydederse?

Durum, birim ve görevli alanları güncellemede kontrol edilir. Eski durumla işlem reddedilir. EF çakışmasında kullanıcıya yenileme mesajı gösterilir.

`src/BelediyeBasvuru.Infrastructure/Data/Configurations/BasvuruConfiguration.cs:59`  ·  `IsConcurrencyToken`

## Telefonun tamamı tarayıcıya gidiyor mu?

Razor telefonun son dört hanesiyle maskeli metni üretir. Tarayıcıda İncele düğmesini ve üretilmiş HTML özniteliğini göster. Tam numara personel ekranına yazılmaz.

`src/BelediyeBasvuru.Web/Views/Basvuru/Personel.cshtml:97`  ·  `data-vatandas`