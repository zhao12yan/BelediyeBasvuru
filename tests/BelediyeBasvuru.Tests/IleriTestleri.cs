using BelediyeBasvuru.Infrastructure.Data;
using BelediyeBasvuru.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BelediyeBasvuru.Tests;

public class IleriTestleri
{
    [Fact]
    public void BosVeriVeHedefSiniri()
    {
        using var app = new TestUygulamasi();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tarih = new DateTime(2026,12,1,0,0,0,DateTimeKind.Utc);
        var bos = IleriIstatistik.Hesapla(db, tarih);
        Assert.Equal(0, bos.Asim + bos.Gun + bos.Itiraz);
        db.Basvurular.Add(new() { HizmetId=1, BirimId=1, Durum="Atandi", OlusturulmaTarihi=tarih });
        db.SaveChanges();
        Assert.Equal(0, IleriIstatistik.Hesapla(db, tarih.AddDays(10)).Asim);
        Assert.Equal(100, IleriIstatistik.Hesapla(db, tarih.AddDays(10).AddSeconds(1)).Asim);
    }
}
