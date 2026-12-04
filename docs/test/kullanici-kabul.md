# Kullanıcı Kabul Testi (UAT) — %60 Teslimi

**Sahibi:** Kişi 2 (Süleyman Aydoğdu) · **Destek:** Kişi 5 (Serhat Nas)
**İlgili:** `docs/test/kabul-kriterleri.md` (K60-01…07), `docs/test/test-raporu.md`

> **Durum: geliştirici provası yapıldı, gerçek kullanıcı oturumu bekleniyor.**
> Aşağıdaki "Prova" sütunu, geliştiricinin yerel ortamda (LocalDB, `http://localhost:5248`) örnek hesaplarla
> tarayıcıdan yaptığı uçtan uca denemedir (05.12.2026). Bu, gerçek bir vatandaş/personel ile yapılmış kabul
> testi DEĞİLDİR. "Kullanıcı" sütunları sunum öncesi ekipten olmayan en az bir kişiyle doldurulacaktır.

## Ortam

| Öğe | Değer |
|---|---|
| Adres | `http://localhost:5248` (Development) |
| Veritabanı | SQL Server LocalDB `BelediyeBasvuru` (migration'lar uygulanmış, Birim 1–5 başlangıç verisi) |
| Hesaplar | `vatandas@ornek.test`, `personel@ornek.test` (Birim 1 — Fen İşleri), `yonetici@ornek.test` |
| Parolalar | Depoda YOK; geliştiricinin user-secrets'ı / yerel not dosyası |
| Bilinen sınır | Başvurular şimdilik bellek içi servistedir (H2-K3 #30 bekleniyor): uygulama yeniden başlayınca başvurular silinir, **denetim kaydı (durum geçmişi) veritabanında kalır**. |

## Senaryolar

| # | Rol | Adımlar | Beklenen | Prova (05.12.2026) | Kullanıcı | Not |
|---|---|---|---|---|---|---|
| U1 | Vatandaş | Giriş → *Başvuru Oluştur* → Kategori "Fen İşleri", başlık + açıklama | 1. adım doğrulanır, 2. adıma geçilir | ✅ | ☐ | |
| U2 | Vatandaş | 2. adımda mahalle seç | Harita mahalleye gider, işaret merkezde; "Mahalle merkezi kullanılacak" yazar | ✅ | ☐ | |
| U3 | Vatandaş | Haritada sorunun yerine tıkla | "Seçilen nokta: 37.89…, 41.14…" yazar; Batman dışına tıklanınca uyarı çıkar, nokta alınmaz | ✅ | ☐ | Harita Batman sınır kutusuyla kilitli |
| U4 | Vatandaş | 3. adımda 1 PNG fotoğraf sürükle-bırak | Önizleme çıkar, sayaç 1/3 | ✅ | ☐ | |
| U5 | Vatandaş | 4. adım → KVKK onayı → Gönder | Takip numarası ekranı; "ilgili birime otomatik yönlendirildi" | ✅ `BLD-2026-000002-2` | ☐ | |
| U6 | Vatandaş | Üst menü *Başvurularım* | Yalnız kendi başvurusu, durum rozeti "Birime Atandı" | ✅ | ☐ | |
| U7 | Vatandaş | *Ayrıntı* | Kategori, birim, haritadaki nokta (OSM bağlantısı), fotoğraf, durum geçmişi (Vatandaş → Sistem) | ✅ | ☐ | |
| U8 | Personel | Giriş → *Personel Paneli* | Yalnız Birim 1 başvuruları; U5'teki kayıt listede | ✅ | ☐ | |
| U9 | Personel | *İncele / İşlem Yap* | Pencerede açıklama, **fotoğraf**, durum geçmişi; seçenekler yalnız "İşlemde / Reddedildi" | ✅ | ☐ | |
| U10 | Personel | Durum "İşlemde" + not → Kaydet | "durum İşlemde olarak güncellendi"; geçmişe personel satırı eklenir | ✅ | ☐ | |
| U11 | Personel | `/Yonetim` adresine git | 403 "Bu sayfaya erişim yetkiniz yok" | ✅ | ☐ | |
| U12 | Herkes (girişsiz) | *Başvuru Sorgula* → takip no + telefonun son 4 hanesi | Zaman çizelgesi tarihli (Yeni, Atandı, İşlemde); ad/telefon/adres/**personel notu görünmez** | ✅ | ☐ | FR-22 |
| U13 | Herkes | Yanlış son 4 hane | Tek tip "Bilgiler eşleşmedi." | ✅ (otomatik testte) | ☐ | FR-21 |
| U14 | Yönetici | Giriş → *Yönetim* | G1–G5 gerçek başvurulardan; U5 sonrası G2 "Bugünkü Yeni Başvuru" = 1 | ✅ G1=2, G2=1 | ☐ | G1'e örnek kayıt da dahil |
| U15 | Vatandaş | Telefonda (375 px) U1–U7 | Adımlar tek sütun, harita 240 px, düğmeler taşmaz | ☐ | ☐ | Sunum öncesi yapılacak |

## Kullanıcı oturumu için yönerge

1. Katılımcıya yalnız görevi söyleyin ("Evinizin önündeki çukuru belediyeye bildirin ve takip edin"); ekranı anlatmayın.
2. Takıldığı yeri "Not" sütununa yazın; 1 dakikadan uzun takılma = bulgu.
3. Bitince 1–5 arası: *Kolaydı / Güvendim / Tekrar kullanırım*. Ortalamayı buraya ekleyin.

| Katılımcı | Tarih | Tamamlanan senaryo | Takıldığı yer | Puan (1–5) |
|---|---|---|---|---|
| | | | | |
