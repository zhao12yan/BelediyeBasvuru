# Başvuru Servis Sözleşmesi (H1-K3)

Bu doküman, `BelediyeBasvuru.Core` katmanında tanımlanan servis arayüzlerini, girdi/çıktı modellerini (DTO) ve veritabanı/ilişki ihtiyaçlarını (K4 ve K2 için) belirler.

---

## 1. Veri Modelleri (DTO)

### `BasvuruOlusturDto` (Girdi — K2 Ön Yüz Formu)
| Alan | Tip | Açıklama |
| :--- | :--- | :--- |
| `TcKimlikNo` | `string` | Başvuru yapan vatandaşın T.C. kimlik numarası |
| `AdSoyad` | `string` | Başvuru yapanın adı ve soyadı |
| `Telefon` | `string` | İletişim telefon numarası |
| `Eposta` | `string` | İletişim e-posta adresi |
| `KategoriId` | `int` | Başvuru kategorisi (K4 `Kategoriler` tablosu ile ilişkili) |
| `Konu` | `string` | Başvuru başlığı / kısa konu |
| `Aciklama` | `string` | Başvurunun detaylı açıklaması |
| `Adres` | `string` | Olayın/talebin gerçekleştiği açık adres |

### `BasvuruDetayDto` (Çıktı — Listeleme & Detay)
| Alan | Tip | Açıklama |
| :--- | :--- | :--- |
| `Id` | `int` | Birincil anahtar |
| `TakipNo` | `string` | Vatandaşın sorgulama yapacağı benzersiz takip kodu (`BLD-YYYY-XXXX`) |
| `TcKimlikNo` | `string` | Vatandaş T.C. kimlik numarası |
| `AdSoyad` | `string` | Vatandaş ad soyad |
| `KategoriId` | `int` | Kategori ID |
| `BirimId` | `int?` | Atanan belediye birimi ID (ilk aşamada `null` olabilir) |
| `AtananPersonelId` | `int?` | Sorumlu personel ID (opsiyonel) |
| `Konu` | `string` | Başvuru konusu |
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
* `Basarili` (`bool`): İşlemin başarı durumu.
* `Mesaj` (`string`): Kullanıcıya/çağıran katmana dönülen bilgi veya hata mesajı.

---

## 2. Servis Arayüz Sınırları (`Core/Interfaces`)

### `IBasvuruService`
* `List<BasvuruDetayDto> TumBasvurulariGetir()` — Tüm başvuruları listeler.
* `BasvuruDetayDto? BasvuruGetirById(int id)` — ID ile tek başvuru döner; yoksa `null`.
* `BasvuruDetayDto? BasvuruGetirByTakipNo(string takipNo)` — Takip numarası ile başvuru döner.
* `int BasvuruOlustur(BasvuruOlusturDto dto)` — Yeni başvuruyu `Yeni` durumunda oluşturur ve ID döner.
* `IslemSonucu BasvuruDurumGuncelle(DurumGuncelleDto dto)` — `BasvuruGecisKurallari` üzerinden doğrulama yapar; kayıt yoksa veya kural ihlali varsa hata döner ve kaydı değiştirmez.

### `IAtamaService`
* `IslemSonucu OtomatikAta(int basvuruId, int kategoriId)` — Kategoriye göre ilgili birime ilk atamayı yapar.
* `IslemSonucu BirimeYonlendir(int basvuruId, int hedefBirimId, string gerekce)` — Başvuruyu gerekçesiyle başka birime yönlendirir.

### `IDosyaService`
* `IslemSonucu DosyaYukle(int basvuruId, string dosyaAdi, byte[] icerik)` — Başvuruya belge/fotoğraf ekler.
* `List<string> BasvuruDosyalariniGetir(int basvuruId)` — Başvuruya ait dosya adlarını/yollarını listeler.

### `IBildirimService`
* `void DurumDegisikligiBildir(int basvuruId, BasvuruDurumu yeniDurum, string mesaj)` — Durum değişikliğinde ilgili taraflara bildirim tetikler.

---

## 3. Veritabanı ve İlişki İhtiyaçları (K4 / Yusuf İçin)

Gerçek servis (`H2-K3`) aşamasına geçerken `Basvurular` tablosu şu alan ve ilişkileri desteklemelidir:
* **Temel Alanlar:** `Id`, `TakipNo` (unique index), `TcKimlikNo`, `AdSoyad`, `Telefon`, `Eposta`, `Konu`, `Aciklama`, `Adres`, `Durum`, `OlusturmaTarihi`, `GuncellemeTarihi`.
* **Yabancı Anahtarlar (FK):** `KategoriId` (zorunlu), `BirimId` (nullable), `AtananPersonelId` (nullable).
* **Tarihçe / Log İhtiyacı:** Durum değişiklikleri, yönlendirme gerekçeleri ve itiraz notlarının saklanacağı bir `BasvuruHareketleri` (veya `DurumGecmisi`) tablosu önerilir (`BasvuruId`, `EskiDurum`, `YeniDurum`, `IslemYapanRol`, `HedefBirimId`, `Gerekce`, `IslemTarihi`).