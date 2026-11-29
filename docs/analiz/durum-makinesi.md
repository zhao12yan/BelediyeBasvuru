# Başvuru Durum Makinesi (H1-K3)

Bu doküman, belediye başvuru sistemindeki başvuru durumlarını, izinli geçişleri, rol yetkilerini ve yönlendirme/itiraz koşullarını tanımlar.

## 1. Durumlar

| Durum | Açıklama |
| :--- | :--- |
| **Yeni** | Vatandaş tarafından oluşturulan, henüz bir birime/personele atanmamış başvuru. |
| **Atandi** | İlgili belediye birimine ve sorumlu personele atanmış başvuru. |
| **Islemde** | Birim personeli tarafından inceleme veya saha çalışması başlatılmış başvuru. |
| **Cozuldu** | İşlemi tamamlanmış ve çözüm bilgisi girilmiş başvuru. |
| **Kapatildi** | Vatandaş onayı veya süre dolumu ile kesin olarak sonlandırılmış başvuru (uç durum). |
| **Reddedildi** | Geçersiz, kapsam dışı veya hatalı olduğu gerekçesiyle reddedilmiş başvuru (uç durum). |

---

## 2. İzinli Geçiş Tablosu

| Mevcut Durum | Hedef Durum | Geçiş Türü | Yetkili Rol(ler) | Zorunlu Koşullar |
| :--- | :--- | :--- | :--- | :--- |
| `Yeni` | `Atandi` | Otomatik / Manuel Atama | Sistem, Yönetici | Hedef birim (ve varsa sorumlu personel) belirlenmelidir. |
| `Yeni` | `Reddedildi` | Reddetme | Yönetici | **Ret gerekçesi** zorunludur (geçersiz/spam başvuru). |
| `Atandi` | `Islemde` | İşleme Alma | Birim Personeli | Sadece başvurunun atandığı birimdeki yetkili personel yapabilir. |
| `Atandi` | `Atandi` | Başka Birime Yönlendirme | Birim Personeli, Yönetici | **Hedef birim** farklı olmalı ve **gerekçe (not)** zorunludur. |
| `Atandi` | `Reddedildi` | Reddetme | Birim Personeli, Yönetici | **Ret gerekçesi** zorunludur. |
| `Islemde` | `Cozuldu` | Çözümleme | Birim Personeli | **Çözüm açıklaması** zorunludur. |
| `Islemde` | `Atandi` | Başka Birime Yönlendirme | Birim Personeli, Yönetici | **Hedef birim** farklı olmalı ve **gerekçe (not)** zorunludur. |
| `Islemde` | `Reddedildi` | Reddetme | Birim Personeli, Yönetici | **Ret gerekçesi** zorunludur. |
| `Cozuldu` | `Kapatildi` | Kapatma | Vatandaş, Sistem, Yönetici | Vatandaş onayı veya belirlenen itiraz süresinin dolması. |
| `Cozuldu` | `Islemde` | İtiraz (Yeniden Açma) | Vatandaş, Yönetici | **İtiraz gerekçesi** zorunludur. Başvuru ilgili birime geri döner. |

> **Yasak Geçişler:** Yukarıdaki tabloda yer almayan tüm geçişler (örneğin `Yeni` → `Cozuldu`, `Kapatildi` → `Islemde`, `Reddedildi` → `Atandi`) sistem tarafından engellenir ve hata döndürülür. `Kapatildi` ve `Reddedildi` uç durumlardır; bu durumlardan başka bir duruma geçiş yapılamaz.

---

## 3. Yönlendirme ve İtiraz İçin Özel Kurallar

Durum çiftinin geçerli olması tek başına yeterli değildir. Aşağıdaki iki işlemde ek doğrulamalar zorunludur:

- **Başka Birime Yönlendirme (`Atandi → Atandi` ve `Islemde → Atandi`):**
  - **Rol:** Yalnızca `BirimPersoneli` veya `Yonetici` yapabilir (`Vatandas` yapamaz).
  - **Hedef Birim:** Mevcut birimden farklı, geçerli bir hedef birim ID'si verilmelidir.
  - **Gerekçe:** Boş olmayan bir yönlendirme gerekçesi girilmelidir.
- **Çözüme İtiraz (`Cozuldu → Islemde`):**
  - **Rol:** Yalnızca başvurunun sahibi olan `Vatandas` veya `Yonetici` yapabilir (`BirimPersoneli` yapamaz).
  - **Gerekçe:** Boş olmayan bir itiraz gerekçesi girilmelidir.

---

## 4. UML Durum Diyagramı

```mermaid
stateDiagram-v2
    [*] --> Yeni : Başvuru Oluşturuldu
    Yeni --> Atandi : Birime/Personele Atama
    Yeni --> Reddedildi : Reddedildi (Yönetici + Gerekçe)

    Atandi --> Islemde : İşleme Alındı
    Atandi --> Atandi : Başka Birime Yönlendirme (Rol + Hedef Birim + Gerekçe)
    Atandi --> Reddedildi : Reddedildi (Gerekçe)

    Islemde --> Cozuldu : Çözümlendi (Çözüm Notu)
    Islemde --> Atandi : Başka Birime Yönlendirme (Rol + Hedef Birim + Gerekçe)
    Islemde --> Reddedildi : Reddedildi (Gerekçe)

    Cozuldu --> Kapatildi : Onaylandı / Süre Doldu
    Cozuldu --> Islemde : İtiraz (Rol + Gerekçe)

    Kapatildi --> [*]
    Reddedildi --> [*]