# Başvuru Servis Sözleşmesi (H1-K3)

Bu doküman, `BelediyeBasvuru.Core` katmanında tanımlanan servis arayüzlerini, girdi/çıktı modellerini (DTO) ve veritabanı/ilişki ihtiyaçlarını (K4 ve K2 için) belirler.

---

## 1. Veri Modelleri (DTO)

### `BasvuruOlusturDto` (Girdi — K2 Ön Yüz Formu)
| Alan | Tip | Açıklama |
| :--- | :--- | :--- |
| `TcKimlikNo` | `string?` | Oturum açan vatandaştan veya formdan opsiyonel olarak gelir |
| `AdSoyad` | `string?` | Başvuru yapanın adı ve soyadı (opsiyonel) |
| `Telefon` | `string?` | İletişim telefon numarası (opsiyonel) |
| `Eposta` | `string?` | İletişim e-posta adresi (opsiyonel) |
| `KategoriId` | `int` | Başvuru kategorisi (K4 `Kategoriler` tablosu ile ilişkili) |
| `Baslik` | `string` | Başvuru başlığı (5–120 karakter) |
| `Aciklama` | `string` | Başvurunun detaylı açıklaması (20–2000 karakter) |
| `MahalleId` | `int` | Seçilen mahalle/bölge ID |
| `AdresTarifi` | `string?` | Cadde, sokak ve açık adres tarifi (opsiyonel) |
| `Enlem` | `double?` | Konum enlem bilgisi |
| `Boylam` | `double?` | Konum boylam bilgisi |
| `KvkkOnayi` | `bool` | 6698 sayılı KVKK aydınlatma metni onayı |

### `BasvuruDetayDto` (Çıktı — Listeleme & Detay)
| Alan | Tip | Açıklama |
| :--- | :--- | :--- |
| `Id` | `int` | Birincil anahtar |
| `TakipNo` | `string` | Vatandaşın sorgulama yapacağı benzersiz takip kodu (`BLD-YYYY-XXXXXX-X`) |
| `TcKimlikNo` | `string` | Vatandaş T.C. kimlik numarası |
| `AdSoyad` | `string` | Vatandaş ad soyad |
| `KategoriId` | `int` | Kategori ID |
| `MahalleId` | `int` | Mahalle/bölge ID |
| `AdresTarifi` | `string?` | Açık adres tarifi |
| `Enlem` | `double?` | Konum enlem bilgisi |
| `Boylam` | `double?` | Konum boylam bilgisi |
| `BirimId` | `int?` | Atanan belediye birimi ID (ilk aşamada `null` olabilir) |
| `AtananPersonelId` | `int?` | Sorumlu personel ID (opsiyonel) |
| `Konu` | `string` | Başvuru başlığı/konusu |
| `Aciklama` | `string` | Başvuru açıklaması |
| `Durum` | `BasvuruDurumu` | Güncel durum (`Yeni`, `Atandi`, `Islemde`, `Cozuldu`, `Kapatildi`, `Reddedildi`) |
| `OlusturmaTarihi` | `DateTime` | Oluşturulma zamanı (UTC) |
| `GuncellemeTarihi` | `DateTime?` | Son işlem zamanı (UTC) |

### `DurumGuncelleDto` (Girdi — Durum Değişikliği / Yönlendirme / İtiraz)
| Alan | Tip | Açıklama |
| :--- | :--- | :--- |
| `BasvuruId` | `int` | İşlem yapılacak başvuru ID |
| `HedefDurum` | `BasvuruDurumu` | Geçilmek istenen yeni durum |
| `IslemYapanRol` | `KullaniciRolu` | İşlemi yapan kullanıcı rolü (`Vatandas`, `BirimPersoneli`, `Yonetici`, `Sistem`) |
| `HedefBirimId` | `int?` | İlk atama ve başka birime yönlendirmede zorunlu hedef birim ID |
| `Gerekce` | `string?` | Yönlendirme, reddetme, çözümleme ve itiraz işlemlerinde zorunlu açıklama |

### `IslemSonucu` (Standart Yanıt)
- `Basarili` (`bool`): İşlemin başarı durumu.
- `Mesaj` (`string`): Kullanıcıya/çağıran katmana dönülen bilgi veya hata mesajı.

---

## 2. Servis Arayüz Sınırları (`Core/Interfaces`)

### `IBasvuruService`
- `List<BasvuruDetayDto> TumBasvurulariGetir()` — Tüm başvuruları listeler.
- `BasvuruDetayDto? BasvuruGetirById(int id)` — ID ile tek başvuru döner; yoksa `null`.
- `BasvuruDetayDto? BasvuruGetirByTakipNo(string takipNo)` — Takip numarası ile başvuru döner.
- `int BasvuruOlustur(BasvuruOlusturDto dto)` — Yeni başvuruyu `Yeni` durumunda oluşturur ve ID döner.
- `IslemSonucu BasvuruDurumGuncelle(DurumGuncelleDto dto)` — `BasvuruGecisKurallari` üzerinden doğrulama yapar; kayıt yoksa veya kural ihlali varsa hata döner ve kaydı değiştirmez.

### `IAtamaService`
- `IslemSonucu OtomatikAta(int basvuruId, int kategoriId)` — Kategoriye göre ilgili birime ilk atamayı yapar.
- `IslemSonucu BirimeYonlendir(int basvuruId, int hedefBirimId, string gerekce)` — Başvuruyu gerekçesiyle başka birime yönlendirir.

### `IDosyaService`
- `IslemSonucu DosyaYukle(int basvuruId, string dosyaAdi, byte[] icerik)` — Başvuruya belge/fotoğraf ekler.
- `List<string> BasvuruDosyalariniGetir(int basvuruId)` — Başvuruya ait dosya adlarını/yollarını listeler.
- **Yükleme Kuralları (K2 Uyumu):** Başvuru başına en fazla 3 fotoğraf yüklenebilir; yalnızca `JPG`, `PNG` ve `WebP` formatları desteklenir ve dosya başına boyut sınırı 5 MB'dır.

### `IBildirimService`
- `void DurumDegisikligiBildir(int basvuruId, BasvuruDurumu yeniDurum, string mesaj)` — Durum değişikliğinde ilgili taraflara bildirim tetikler.

---

## 3. Veritabanı ve İlişki İhtiyaçları (K4 / Yusuf İçin)

Gerçek servis (`H2-K3`) aşamasına geçerken `Basvurular` tablosu şu alan ve ilişkileri desteklemelidir:
- **Temel Alanlar:** `Id`, `TakipNo` (unique index, `BLD-YYYY-XXXXXX-X`), `TcKimlikNo`, `AdSoyad`, `Telefon`, `Eposta`, `Konu`, `Aciklama`, `AdresTarifi`, `Enlem`, `Boylam`, `KvkkOnayi`, `Durum`, `OlusturmaTarihi`, `GuncellemeTarihi`.
- **Yabancı Anahtarlar (FK):** `KategoriId` (zorunlu), `MahalleId` (zorunlu), `BirimId` (nullable), `AtananPersonelId` (nullable).
- **Tarihçe / Log İhtiyacı:** Durum değişiklikleri, yönlendirme gerekçeleri ve itiraz notlarının saklanacağı bir `BasvuruHareketleri` (veya `DurumGecmisi`) tablosu önerilir (`BasvuruId`, `EskiDurum`, `YeniDurum`, `IslemYapanRol`, `HedefBirimId`, `Gerekce`, `IslemTarihi`).