using BelediyeBasvuru.Infrastructure.Data;
using BelediyeBasvuru.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BelediyeBasvuru.Tests;

// SINIF (class): İleri istatistiklerin (G6, G7, G9) sınır durumlarını (edge cases) test eden xUnit test sınıfı.
public class IleriTestleri
{
    // [Fact]: Parametresiz xUnit testi — hem boş veritabanını hem de G7 (SLA / Hedef Süre Aşımı) tam sınır saniyesini dener.
    [Fact]
    public void BosVeriVeHedefSiniri()
    {
        using var app = new TestUygulamasi();                                     // Bellekte (in-memory) temiz bir test uygulaması ayağa kaldırır.
        using var scope = app.Services.CreateScope();                             // DI kapsamı açar (test bitince otomatik kapanır).
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();        // Test veritabanı bağlamını (AppDbContext) alır.
        var tarih = new DateTime(2026,12,1,0,0,0,DateTimeKind.Utc);               // Sabit referans başlangıç tarihi (1 Aralık 2026 00:00 UTC).

        // 1. BOŞ VERİTABANI TESTİ: Hiç başvuru yokken sıfıra bölme hatası olmamalı; G7 (Asim), G6 (Gun) ve G9 (Itiraz) hepsi 0 dönmeli.
        var bos = IleriIstatistik.Hesapla(db, tarih);
        Assert.Equal(0, bos.Asim + bos.Gun + bos.Itiraz);

        // 2. HEDEF SÜRE SINIR TESTİ (G7): HizmetId=1 (Fen İşleri — hedef süresi 10 gün) için açık ("Atandi") bir başvuru ekler.
        db.Basvurular.Add(new() { HizmetId=1, BirimId=1, Durum="Atandi", OlusturulmaTarihi=tarih });
        db.SaveChanges();

        // Tam 10. günde (10 gün 0 saniye) henüz hedef AŞILMADIĞI için G7 aşım oranı %0 olmalıdır (> operatörü kontrolü).
        Assert.Equal(0, IleriIstatistik.Hesapla(db, tarih.AddDays(10)).Asim);
        // 10 gün + 1 saniye geçtiği anda hedef kesin olarak aşıldığı için G7 aşım oranı %100 olmalıdır.
        Assert.Equal(100, IleriIstatistik.Hesapla(db, tarih.AddDays(10).AddSeconds(1)).Asim);
    }
    // BLOK ÖZETİ (IleriTestleri): Boş veritabanında sıfıra bölme hatası olmadan 0 döndüğünü ve 10 günlük SLA hedefinin
    // tam 10. günde aşılmayıp (%0), 10 gün + 1 saniye sonra aşıldığını (%100) otomatik olarak kanıtlar.
}
