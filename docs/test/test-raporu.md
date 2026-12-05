# Test Raporu

**Sahibi:** Kişi 5 (Serhat Nas) · **Görevler:** H1-K5 (#27), H2-K5 (#32), H3-K5 (#37), H4-K5 (#41)
**Son güncelleme:** 05.12.2026 · **Hedef dal:** `main` · **Önceki sürüm:** 27.11.2026

> Bu rapor `main`'de **gerçekten çalışan** testleri ve **hâlâ bekleyen** işleri ayırır.
> Bellek içi (Mock) servisle geçen kontroller "gerçek veritabanı testi" olarak sunulmaz.

## 0. Özet

| Ölçü | Değer |
|---|---|
| Toplam otomatik test | **129** (27.11'de 26) |
| Sonuç (yerel, LocalDB ile, `VERITABANI_TESTI_ZORUNLU=1`) | **129 geçti, 0 kaldı, 0 atlandı** |
| CI | GitHub Actions + SQL Server 2022 konteyneri (her PR'da) |
| Kullanıcı kabul (UAT) | Geliştirici provası yapıldı (`docs/test/kullanici-kabul.md`); gerçek kullanıcı oturumu bekleniyor |

Çalıştırma:

```powershell
$env:ConnectionStrings__Default="Server=(localdb)\mssqllocaldb;Trusted_Connection=True;TrustServerCertificate=True"
$env:VERITABANI_TESTI_ZORUNLU="1"
dotnet test
```

## 1. Çalışan Testler (sınıf bazında)

| Test sınıfı | Adet | Tür | Kapsam | Veri kaynağı |
|---|---|---|---|---|
| `IskeletTestleri` | 1 | Smoke | Ana sayfa 200 | Test sunucusu |
| `KimlikTestleri` (K1) | 11 | Entegrasyon | Kayıt, giriş, çıkış, kilitleme, rol yönlendirmeleri, `/Yonetim` 403 | SQLite (bellek) + gerçek Identity |
| `ErisimKurallariTestleri` (K1) | 17 | Birim | Sahip / aynı birim / yönetici kuralı (H3-K1) | Saf kod |
| `KayitErisimPolicyTestleri` (K1) | 1 | Birim | Kayıt erişim politikası | Saf kod |
| `HesapYonetimiTestleri` (K1) | 1 | Entegrasyon | Rol/birim değişikliği + denetim kaydı | SQLite |
| `CsrfVeBaslikTestleri`, `IstekSiniriTestleri` (K1) | 5 + 1 | Güvenlik | CSRF jetonu zorunlu, güvenlik başlıkları (CSP, X-Frame…), 429 | Test sunucusu |
| `BasvuruAkisTestleri` (K5) | 14 | Birim | Durum geçişleri, yaşam döngüsü | `BasvuruGecisKurallari`, Mock |
| `BasvuruGecisVeServisTestleri` (K3) | 19 | Birim | Rol + gerekçe kuralları, Mock servis | Mock |
| `DosyaDepolamaServisiTestleri` (K4) | 5 | Birim | Boyut, uzantı, imza (magic byte), yol dışına çıkma (`../`) | Geçici klasör |
| `BasvuruPortaliTestleri` (K2) | 45 | Entegrasyon | Aşağıda ayrıntı | SQLite + Mock + bellek dosya deposu |
| `IstatistikServisiTestleri` (K5, #41) | 2 | Birim | G1–G5 gerçek kayıtlardan; boş listede sıfırlar | Sabit liste |
| `SahteIstatistikServisiTestleri` (K5) | 4 | Birim | Örnek verinin kendi tutarlılığı (tasarım için kaldı) | Örnek veri |
| `YonetimPaneliTestleri` | 1 | Smoke | `/Yonetim` yöneticiye 200 | Gerçek `IstatistikServisi` |
| `VeritabaniTestleri` | 2 | Veritabanı | Migration'lar SQL Server'da; 3 rol + **Birim 1–5 başlangıç verisi**; kullanıcı yaz/oku | **Gerçek SQL Server** |

### `BasvuruPortaliTestleri` ayrıntısı

| Konu | Test | Kanıtladığı |
|---|---|---|
| Form | Girişsiz → giriş sayfası; personel → 403; vatandaş 4 adımı görür | FR-10 |
| Otomatik atama | 5 kategori × kendi birimi (Theory) | FR-30, Yusuf'un başlangıç verisi |
| Doğrulama | Telefon, KVKK, mahalle, kategori, sahte PNG, 3'ten fazla foto | FR-12, FR-13 |
| **Harita** (#22) | Nokta kaydedilir; Batman dışı / virgüllü / yarım / harf reddedilir; sayfada Leaflet + SRI + `data-lat="37.892"` | FR-11, tr-TR ondalık hatası yok |
| **Başvurularım / Detay** | Yalnız kendi kayıtları; başkasının kaydı ve başka birimin kaydı 404; aynı birim personeli görür; girişsiz → giriş | H3-K1 |
| **Fotoğraf** | Sahip ve aynı birim personeli görür (`image/png`, `no-store`); başka birim, birimsiz personel, anonim, olmayan sıra → engel | FR-13, H3-K1 |
| Sorgu | Doğru bilgi → zaman çizelgesi **tarihli**; kişisel veri ve **personel notu görünmez**; yanlış bilgi → tek tip mesaj; CSRF'siz 400 | FR-20…22 |
| Personel | Yalnız kendi birimi; pencerede foto + geçmiş; İşlemde/Çözüldü; kapatamaz; başka birim 403; kısa not reddi; yönetici kuyruktakini reddeder | H3-K1, BasvuruGecisKurallari |
| **Denetim izi** (H6-K1) | Oluşturma (vatandaş) + atama (Sistem) + güncelleme (personel) = 3 satır, eski/yeni değer ve IP; yasak geçişte satır yazılmaz | Veritabanına yazılan iz |

## 2. Hâlâ Bekleyen

| Bekleyen | Görev / Sahip | Etki |
|---|---|---|
| Başvuruların veritabanında kalıcı olması (EF Core servisi) | H2-K3 #30 — Ahmet | Şimdilik bellek içi: uygulama yeniden başlayınca başvurular silinir. Ekranlar ve `IstatistikServisi` DI satırı değişince **değişmeden** veritabanını kullanır. Denetim kaydı zaten veritabanında. |
| Başka birime yönlendirme (Atandı → Atandı, birim seçimi) | H3-K3 #34 — Ahmet | Personel penceresinde bu seçenek yok |
| Gerçek kullanıcıyla UAT + mobil (375 px) deneme | K2 + K5 | `kullanici-kabul.md` "Kullanıcı" sütunu boş |
| `vatandas2@`, `personel2@` örnek hesapları | K1 | 403 senaryoları otomatik testte var, elle demo için hesap yok |
