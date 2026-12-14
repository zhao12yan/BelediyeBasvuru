# Serhat Nas · Yönetim, göstergeler ve test kanıtı

/Yonetim • /Kurum/Panel

Paneli aç. Yeni bir duyuru yayımla ve vatandaş penceresinden doğrula. Kategori hedef süresini göster. İtirazdan sonra yönetimi yenileyip yeniden açılma oranını açıkla. Test çıktısıyla bitir.

## İstatistikler gerçek mi?

G1 açık kayıtları, G2 Türkiye günündeki yeni başvuruları sayar. G3 durum, G4 kategori dağılımı, G5 son yedi gündür. Yeni kayıt öncesi ve sonrasında paneli yenile.

`src/BelediyeBasvuru.Infrastructure/Services/IstatistikServisi.cs:16`  ·  `OzetGetirAsync`

## Ortalama süreyi nasıl buldunuz?

G6 yalnız şu an Çözüldü durumundaki kayıtları kullanır. Son çözüm zamanı ile açılış farkı gün cinsindendir. G8 aynı hesabı birime göre gruplar.

`src/BelediyeBasvuru.Infrastructure/Services/IleriIstatistik.cs:26`  ·  `LastOrDefault`

## Süre aşımı nasıl hesaplanır?

Hedefi kesin olarak geçen açık kayıtların sayısı tüm açık kayıtlara bölünür. İlk veride Temizlik 2, Fen İşleri 10 gündür. Hedefler ders için varsayımdır.

`src/BelediyeBasvuru.Infrastructure/Services/IleriIstatistik.cs:22`  ·  `HedefGun`

## İki itiraz oranı iki kez artırır mı?

Ardışık hareketlerde Çözüldü ve İşlemde çiftini ararız. Pay en az bir kez yeniden açılan benzersiz başvurulardır. Payda daha önce çözülmüş başvurulardır. Boş paydada sonuç sıfırdır.

`src/BelediyeBasvuru.Infrastructure/Services/IleriIstatistik.cs:29`  ·  `Zip`

## Pasif birim eski kayıtları siler mi?

Silme yerine pasifleştirme kullanılır. Aktif kategori, personel veya devam eden kayıt varsa birim kapatılamaz. Pasif kategori yeni formda çıkmaz.

`src/BelediyeBasvuru.Web/Controllers/KurumController.cs:28`  ·  `Kaydet`

## Kim hangi işlemi yaptı?

İşlem zamanı, aktör, hedef, IP ve değişim kayıt altına alınır. Panel son 100 işlemde kimlikleri kısaltır. Başvuru geçmişi ayrı bir görünüm sunar.

`src/BelediyeBasvuru.Infrastructure/Services/BasvuruDenetimi.cs:24`  ·  `KaydetAsync`

## Yetkisiz işlemleri nasıl sınadınız?

Form doğrulama jetonu olmadan gönderilen isteğin 400 aldığını göster. Aynı dosyada 429 ve başka birime erişim testleri var. Otomatik kontrollerin kapsamını söyle.

`tests/BelediyeBasvuru.Tests/GuvenlikTestleri.cs:110`  ·  `JetonsuzPost`

## Boş veri ve tam eşik gününde ne olur?

Test boş tabloda sıfır bekler. 10 günlük hedef tam 10 günde aşılmaz, bir saniye sonra aşılır. Gerçek kullanıcı memnuniyeti ayrıca ölçülür.

`tests/BelediyeBasvuru.Tests/IleriTestleri.cs:10`  ·  `BosVeriVeHedefSiniri`