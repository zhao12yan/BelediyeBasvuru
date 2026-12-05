# Test Raporu

**Sahibi:** Kişi 5 (Serhat Nas) · **Görevler:** H1-K5 (#27), H2-K5 (#32), H3-K5 (#37), H4-K5 (#41)
**Son güncelleme:** 05.12.2026 (akşam, #75/#76 ve eşzamanlılık düzeltmesi sonrası) · **Hedef dal:** `main` · **Önceki sürümler:** 27.11.2026, 05.12.2026 sabah (129 test)

> Bu rapor `main`'de **gerçekten çalışan** testleri ve **hâlâ bekleyen** işleri ayırır.
> Uygulama artık başvuruları **gerçek EF Core servisiyle** (`BasvuruService`) veritabanına yazar;
> bellek içi `MockBasvuruService` yalnız bazı birim testlerinde kullanılır.

## 0. Özet

| Ölçü | Değer |
|---|---|
| Toplam otomatik test | **178** (27.11'de 26, 05.12 sabah 129) |
| Sonuç (yerel, LocalDB ile, `VERITABANI_TESTI_ZORUNLU=1`) | **178 geçti, 0 kaldı, 0 atlandı** |
| CI | GitHub Actions + SQL Server 2022 konteyneri (her PR'da) + temiz Docker compose kurulumu |
| Elle uçtan uca deneme (05.12) | Vatandaş başvurusu → uygulama yeniden başlatıldı → kayıt duruyor → personel "İşlemde" yaptı → girişsiz sorguda güncel durum, personel notu gizli; 375 px'te 5 sayfada yatay taşma yok |
| Kullanıcı kabul (UAT) | Geliştirici provası yapıldı (`docs/test/kullanici-kabul.md`); gerçek kullanıcı oturumu bekleniyor (#45) |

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
| `BasvuruDogrulamaTestleri` (K3, #30) | 19 | Birim | Başlık/açıklama/adres sınırları, KVKK, Batman koordinat sınırı, T.C. algoritması | Saf kod |
| `BasvuruAtamaTestleri` (K3, #34) | 9 | Birim | Kategori → birim, başka birime yönlendirme yetkisi, vatandaşın personel işlemi yapamaması | Saf kod + Mock |
| `BasvuruTakipTestleri` (K3, #39) | 9 | Birim | Takip no biçimi, telefon son 4 hane, sahiplik (`KullaniciId`), Başvurularım sayfalama/filtre | Mock |
| `BasvuruServisiTestleri` (K3/K4) | 10 | Entegrasyon | Gerçek `BasvuruService`: kalıcı kayıt + takip no, tanımsız kategori/mahalle reddi, adres sınırı, sahiplik + gerçek geçmiş, anonim sorguda not gizli, **eskimiş ekrandan güncelleme reddi, `Durum` eşzamanlılık belirteci, çift gönderim** | SQLite + **gerçek SQL Server** (480 karakterlik adres) |
| `DosyaDepolamaServisiTestleri` (K4) | 5 | Birim | Boyut, uzantı, imza (magic byte), yol dışına çıkma (`../`) | Geçici klasör |
| `BasvuruPortaliTestleri` (K2) | 47 | Entegrasyon | Aşağıda ayrıntı | SQLite + gerçek servis + bellek dosya deposu |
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
| **Eşzamanlı güncelleme** (#38) | İki personel aynı kaydı "Atandı" iken açar; ilki "İşlemde" yapar, ikincinin eski ekrandan gönderdiği "Reddedildi" reddedilir, uyarı gösterilir, denetime yazılmaz | İyimser kilitleme |
| **Çift gönderim** (#37/#38) | Aynı form ikinci kez gönderilir → aynı takip numarası döner, kayıt sayısı 1 artar, "ikinci kez kaydedilmedi" bilgisi | Mükerrer kayıt yok |

## 2. Test Senaryoları: Eşzamanlılık ve Çift Gönderim (#37, #38)

| No | Senaryo | Beklenen | Otomatik test | Sonuç |
|---|---|---|---|---|
| TS-EZ-1 | Personel A ve B aynı başvuruyu "Birime Atandı" iken açar. A "İşlemde" kaydeder, ardından B "Reddedildi" kaydeder | B'nin işlemi reddedilir: "siz incelerken başka biri tarafından güncellendi"; durum "İşlemde" kalır; denetim izinde "Reddedildi" yok | `Guncelle_EskiEkrandanGelenIkinciIslem_ReddedilirVeDenetimeYazilmaz`, `DurumGuncelle_EskiEkranlaGelirse_ReddedilirVeDurumDegismez` | Geçti |
| TS-EZ-2 | İki istek aynı kaydı aynı anda okur; biri yazdıktan sonra diğeri yazar (okuma–yazma arası yarış) | İkinci yazma `DbUpdateConcurrencyException` alır (UPDATE … WHERE Durum = okunan); servis bunu hata mesajına çevirir | `DurumSutunu_EszamanlilikBelirteci_ArayaGirenYazmaSessizceEzilmez` | Geçti |
| TS-CG-1 | Vatandaş "Gönder"e iki kez basar / geri tuşuyla formu yeniden gönderir | Tarayıcıda düğme ilk tıklamada kilitlenir; sunucu 2 dakika içinde aynı başlık + açıklamalı ikinci gönderimde yeni kayıt açmaz, ilk takip numarasını gösterir | `Olustur_AyniBasvuruIkinciKezGonderilirse_YeniKayitAcilmaz`, `CiftGonderim_AyniVatandasAyniMetin_IlkKaydiBulur_FarkliMetinBulmaz` | Geçti |
| TS-CG-2 | Farklı vatandaş veya farklı metin | Yeni kayıt açılır (koruma yalnız aynı kişi + aynı metin) | `CiftGonderim_AyniVatandasAyniMetin_IlkKaydiBulur_FarkliMetinBulmaz` | Geçti |

Bilinen sınır: aynı milisaniyede gelen iki gönderim teorik olarak ikisini de kaydedebilir (kontrol ile kayıt
arasında kilit yok). Bunu tarayıcıdaki düğme kilidi ve başvuru istek sınırı (`IstekSinirlari.Basvuru`) pratikte önler.

## 3. Kapanan Eski Bekleyenler

| Eski bekleyen | Nasıl kapandı |
|---|---|
| Başvuruların veritabanında kalıcı olması (#30) | PR #75: `BasvuruService` (EF Core). Yeniden başlatma sonrası kayıt duruyor (elle denendi). |
| Başka birime yönlendirme kuralları (#34) | PR #76: `BasvuruAtamaKurallari` + testleri. Personel ekranında birim seçimi %100 artımına kaldı. |
| Sahiplik ve gerçek durum geçmişi (#39) | PR #76 + düzeltmeler: sahiplik `KullaniciId` ile; geçmiş `DenetimKayitlari`'ndan. |
| Mobil (375 px) deneme | 05.12'de 5 sayfada yatay taşma yok (elle). |

## 4. Hâlâ Bekleyen

| Bekleyen | Görev / Sahip | Etki |
|---|---|---|
| Gerçek kullanıcıyla UAT | K2 + K5 (#45) | `kullanici-kabul.md` "Kullanıcı" sütunu boş |
| Personel ekranında başka birime yönlendirme seçeneği | K3 (%100) | Kurallar ve testler hazır; ekranda seçim yok |
| `vatandas2@`, `personel2@` örnek hesapları | K1 | 403 senaryoları otomatik testte var, elle demo için hesap yok |
