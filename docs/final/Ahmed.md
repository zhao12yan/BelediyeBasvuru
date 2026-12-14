# Muhammed Ahmed Cihan · Başvuru servisi, atama ve bildirim

/Basvuru/Personel • /Bildirim

Vatandaş penceresini açık bırak. Personelde aynı numarayı bul, işlem notuyla İşlemde yap. Sayacın arttığını göster. Çözüldü yapıp vatandaşın gerekçeli itirazıyla kaydı yeniden aç.

## Web ile servis nasıl konuşuyor?

Controller arayüz üzerinden DTO iletir. Bağımlılık enjeksiyonu somut BasvuruService sınıfını verir. DTO yalnız işlem için gereken alanları taşır.

`src/BelediyeBasvuru.Core/Interfaces/IBasvuruService.cs:11`  ·  `BasvuruOlustur`

## Takip numarası nasıl üretiliyor?

Geçici numarayla ekleme SQL kimliğini verir. Yıl, altı basamaklı kimlik ve kimliğin son rakamıyla BLD numarası oluşur. Son rakam gizli anahtar değildir.

`src/BelediyeBasvuru.Infrastructure/Services/BasvuruService.cs:78`  ·  `geciciTakipNo`

## Çift tıklama iki kayıt açar mı?

Aynı vatandaşın aynı başlık ve açıklaması iki dakika içinde tekrar gelirse önceki başarı ekranına yönlenir. Bu kural farklı açıklamaları birleştirmez.

`src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:42`  ·  `CiftGonderimPenceresi`

## Neden doğrudan çözüldü yapılamıyor?

Atandı durumundan önce İşlemde aşamasına geçilir. Rol ve gerekçe kontrolü sunucudadır. Çözüm ve başka birime yönlendirme için açıklama gerekir.

`src/BelediyeBasvuru.Core/Enums/BasvuruGecisKurallari.cs:42`  ·  `GecisiDogrula`

## Personel yoksa veya birden çoksa?

Birimde aktif personel yoksa görevli alanı boş kalır. Personel eklenince en eski işten başlanır. En az açık işi olan seçilir, eşit yükte kimlik sırası belirleyicidir.

`src/BelediyeBasvuru.Infrastructure/Services/IsKuyrugu.cs:9`  ·  `Dagit`

## İtirazı kim yapabilir?

Vatandaşın kimliği kayıt sahibiyle karşılaştırılır. Beklenen durum Çözüldü olmalıdır. Gerekçeli itiraz İşlemde durumuna döndürür. Onay Kapatıldı yapar.

`src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:337`  ·  `Karar`

## Canlı bağlantı kopunca kayıt kaybolur mu?

Önce durum, geçmiş ve bildirim aynı SQL işlemi içinde kalıcı olur. Sonra SignalR uyarı yollar. Bağlantı kesilse bile Bildirimler listesi veritabanından açılır.

`src/BelediyeBasvuru.Web/Controllers/BasvuruController.cs:172`  ·  `Tamamla`

## Herkese aynı bildirim mi gider?

Hub birim grubunu oturum bilgisinden belirler. Kişisel uyarı hesap kimliğine gider. Oku işlemi hem bildirimin kimliğini hem sahibini denetler.

`src/BelediyeBasvuru.Web/Controllers/BildirimController.cs:14`  ·  `OnConnectedAsync`