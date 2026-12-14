# Buğra Doğan · Proje planı, kimlik ve güvenlik

/Hesap/Giris • /KullaniciYonetimi

Önce üç tarayıcı profili aç. Birinde vatandaş, birinde personel, diğerinde yönetici oturumunu kullan. Gösterim sonunda yedek adımlarını anlat.

## Uygulama ilk nereden çalışıyor?

Web projesi servisleri kaydeder. İstek önce yönlendirme ve hız kontrolünden, sonra kimlik ve yetki denetiminden geçer. En alttaki varsayılan rotayı göster.

`src/BelediyeBasvuru.Web/Program.cs:1`  ·  `AddInfrastructure`

## Neden üç proje var?

Core kuralları ve sözleşmeleri taşır. Infrastructure SQL ve dosya işlemlerini uygular. Web kullanıcı isteğini yönetir. Çözümde üç projeyi ve test projesini aç.

`BelediyeBasvuru.sln:8`  ·  `BelediyeBasvuru.Core`

## Girişte kaç deneme yapılabilir?

Identity beş başarısız denemeden sonra hesabı 15 dakika kilitler. Aynı dosyada sekiz karakter, rakam, küçük ve büyük harf koşullarını göster.

`src/BelediyeBasvuru.Web/Guvenlik/KimlikKurulumu.cs:29`  ·  `MaxFailedAccessAttempts`

## Formdan rol değiştirilirse ne olur?

Yeni hesap vatandaş rolüyle açılır. Yönetici yetkisi ayrı bir denetimden geçer. Kayıt formunda rol seçimi bulunmadığını göster.

`src/BelediyeBasvuru.Web/Controllers/HesapController.cs:18`  ·  `Kayit`

## Başka vatandaşın kaydı görülebilir mi?

Vatandaş için sahiplik, personel için birim eşleşmesi aranır. Yönetici tüm kayıtları görebilir. Detay ve fotoğraf uçları yetkisiz kayıtta 404 döndürür.

`src/BelediyeBasvuru.Core/Yetki/ErisimKurallari.cs:33`  ·  `ErisebilirMi`

## Bir hesabın eski oturumu ne olur?

Rol, birim veya pasiflik değişince güvenlik damgası yenilenir. Sonraki istekte eski çerez geçersizleşir. Yönetici kendi yetkisini değiştiremez.

`src/BelediyeBasvuru.Infrastructure/Kimlik/HesapYonetimi.cs:80`  ·  `UpdateSecurityStampAsync`

## İstek sınırı ile kilitleme aynı mı?

IP başına dakikada giriş için 10, başvuru için 5, sorgu için 30 istek sınırı var. Aşımda 429 döner. Hesap kilidi ayrıca Identity tarafından uygulanır.

`src/BelediyeBasvuru.Web/Guvenlik/IstekSinirlari.cs:22`  ·  `Varsayilanlar`

## Yedekten geri dönüşü nasıl ispatlarız?

Kopyaya geri yüklemeyi, SQL tutarlılık kontrolünü ve fotoğrafların SHA-256 karşılaştırmasını göster. Sunum veritabanının üstüne yazılmaz.

`scripts/Yedek.ps1:43`  ·  `CHECKDB`