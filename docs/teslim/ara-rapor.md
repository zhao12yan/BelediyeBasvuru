# BelediyeBaşvuru · %60 ara sürüm raporu

**5 Aralık 2026 · Kontrol 2 (sunum: 7 Aralık 2026) · `main`**

> Önceki sürüm (21 Kasım) yalnız kimlik ve hesap yönetimini anlatıyordu. Bu sürüm, beş kişinin
> PR #58–#76 ile birleşen ortak çalışmasını ve 5 Aralık'taki doğrulamayı özetler. Ayrıntılı rapor:
> [proje-raporu.md](proje-raporu.md).

## Çalışan bölüm

| Akış | Durum | Kanıt |
|---|---|---|
| Kayıt / giriş / çıkış, 3 rol (Vatandaş, Birim Personeli, Yönetici) | Çalışıyor | `KimlikTestleri`, PR #59 |
| Vatandaş 4 adımlı başvuru formu: kategori, harita (Leaflet), adres, telefon, en çok 3 fotoğraf, KVKK | Çalışıyor, veritabanına kalıcı | PR #70, #73, #75; `BasvuruPortaliTestleri` |
| Otomatik atama: kategori → birim (Sistem rolüyle) | Çalışıyor | 5 kategori × 5 birim testi |
| Personel paneli: yalnız kendi birimi, fotoğraf, geçmiş, durum güncelleme | Çalışıyor | PR #71–#72; 403 testleri |
| Eşzamanlı güncelleme koruması ve çift gönderim koruması | Çalışıyor | Bu sürüm; test-raporu §2 |
| Girişsiz sorgu: takip no + telefon son 4 hane; personel notu gizli | Çalışıyor | PR #70, #76 |
| Başvurularım + Detay (sahiplik kontrollü) | Çalışıyor | PR #73, #76 |
| Yönetim paneli G1–G5 gerçek verilerden | Çalışıyor | PR #74 |
| Denetim izi: her durum değişikliği kim / ne zaman / eski–yeni / IP | Çalışıyor | `DenetimKayitlari` tablosu |

## Doğrulama

- **178 otomatik test**, LocalDB (gerçek SQL Server) ile 178/178 geçti. CI: GitHub Actions + SQL Server 2022 konteyneri + temiz Docker compose kurulumu yeşil.
- Elle uçtan uca deneme: vatandaş başvurusu → uygulama yeniden başlatıldı → kayıt duruyor → personel "İşlemde" yaptı → girişsiz sorguda güncel durum, personel notu görünmüyor.
- 375 px genişlikte ana sayfa, form, Başvurularım, Detay ve Sorgu sayfalarında yatay taşma yok.

## Açık kalanlar (%100 artımı, son teslim 21 Aralık)

| Konu | Sahip |
|---|---|
| Gerçek kullanıcılarla kabul testi (UAT) | Süleyman + Serhat (#45) |
| Personel ekranında başka birime yönlendirme seçeneği (kurallar hazır) | Ahmet |
| Bildirimler, ileri istatistikler (G6–G9) | Ahmet, Yusuf, Serhat |
| Kullanıcı kılavuzu, nihai rapor, yedekten dönüş provası | Buğra, Serhat |

## Teslim içeriği

[Ayrıntılı proje raporu](proje-raporu.md) · [Sunum](sunum.md) · [Soru-cevap provası](soru-cevap.md) ·
[Kurulum ve bakım](../kilavuz/kurulum-bakim.md) · [Demo adımları](../test/kontrol2-demo.md) ·
[Test raporu](../test/test-raporu.md) · [Görev takvimi](../planlama/gantt-v3.md)
