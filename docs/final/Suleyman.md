# Süleyman Aydoğdu · Vatandaş ekranları ve harita

/Basvuru/Olustur • /Basvuru/Basvurularim

Fen İşleri seç. Başlığa “Okul önünde bozuk kaldırım”, açıklamaya “Okul girişindeki taşlar çöktü, onarım rica ediyorum.” yaz. Kültür Mahallesi, 05550001234 ve örnek fotoğrafla başvur.

## Sayfaların ortak menüsü nerede?

Razor ortak başlık ve menüyü yerleştirir. RenderBody o anki görünümü ekler. Vatandaş ve personel menülerini iki pencerede karşılaştır.

`src/BelediyeBasvuru.Web/Views/Shared/_Layout.cshtml:2`  ·  `RenderBody`

## Dört adım nasıl tek kayıt oluyor?

Sayfa tek form kullanır. Kategori, yer, fotoğraf ve onay adımları aynı formdan gönderilir. En sondaki gönder düğmesini ve dosya alanını göster.

`src/BelediyeBasvuru.Web/Views/Basvuru/Olustur.cshtml:82`  ·  `KategoriId`

## Hatalı başlık nerede engelleniyor?

Başlık 5 ile 120, açıklama 20 ile 2000 karakter olmalı. İstemci kullanıcıyı hemen uyarır. Sunucu ModelState ile ayrıca doğrular. Kısa başlıkla İleri düğmesini dene.

`src/BelediyeBasvuru.Web/Models/BasvuruModelleri.cs:13`  ·  `BasvuruFormu`

## Harita çalışmazsa ne olur?

Leaflet işaretçinin konumunu gizli alanlara yazar. Koordinat yoksa sunucu mahalle merkezini alır. Harita altlığı çevrim içi çalışır. Mahalle değiştirip işaretçiyi göster.

`src/BelediyeBasvuru.Web/wwwroot/js/portal.js:46`  ·  `haritayiKur`

## Koordinatı kullanıcı değiştirirse?

Sunucu enlem ve boylamı noktalı sayı biçiminde okur ve Batman için tanımlanan dikdörtgen sınırı kontrol eder. Bu kontrol kesin il sınırı ölçümü değildir.

`src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:72`  ·  `KonumuOku`

## Girişsiz takipte ne görünür?

Takip numarasıyla telefonun son dört hanesi gerekir. Önce hatalı hane, sonra 1234 gir. Sonuçta kişisel bilgiler, ekler ve görevli notu gösterilmez.

`src/BelediyeBasvuru.Web/Views/Basvuru/Sorgula.cshtml:41`  ·  `TelefonSon4`

## İtiraz düğmesi ne zaman çıkar?

Başvuru sahibi çözüldü durumunda gerekçe yazıp yeniden açabilir veya kapatabilir. İşlemden sonra güncellenen geçmişi göster.

`src/BelediyeBasvuru.Web/Views/Basvuru/Detay.cshtml:26`  ·  `gerekce`

## Duyuru ve canlı sayaç nasıl yenilenir?

SignalR olayı gelince tarayıcı okunmamış sayısını sunucudan alır. Yeniden bağlantıda da sayıyı sorar. Duyurular ise /Kurum/Duyurular sayfasında yayımlanan içeriklerdir.

`src/BelediyeBasvuru.Web/wwwroot/js/canli.js:17`  ·  `onreconnected`