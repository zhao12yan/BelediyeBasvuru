
// IIstatistikServisi ve IDosyaDepolamaServisi sözleşmeleri için.
using BelediyeBasvuru.Core.Interfaces;

// AppDbContext sınıfını kullanmak için.
using BelediyeBasvuru.Infrastructure.Data;

// Servislerin implementasyonları için.
using BelediyeBasvuru.Infrastructure.Services;

// UseSqlServer(...) metodu için.
using Microsoft.EntityFrameworkCore;

// IConfiguration için.
using Microsoft.Extensions.Configuration;

// IServiceCollection için.
using Microsoft.Extensions.DependencyInjection;

namespace BelediyeBasvuru.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Veritabanı bağlantı dizesini al.
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "'ConnectionStrings:Default' bağlantı dizesi bulunamadı.");

        // Veritabanı servisi.
        services.AddDbContext<AppDbContext>(
            options => options.UseSqlServer(connectionString));

        // Fotoğraf ve dosya depolama servisi.
        services.AddScoped<IDosyaDepolamaServisi, DosyaDepolamaServisi>();

        // Başvuru servisi (H1-K3 sözleşmesi). ŞİMDİLİK bellek içi: veriler uygulama kapanınca silinir.
        // Kişi 3 (H2-K3 #30): EF Core ile gerçek servis yazılınca bu satır
        //   services.AddScoped<IBasvuruService, BasvuruService>();
        // olarak değişir; ekranlar (Web/Controllers/BasvuruController.cs) değişmez.
        services.AddSingleton<IBasvuruService, MockBasvuruService>();

        // Başvuru denetim izi (H6-K1): oluşturma ve durum değişiklikleri DenetimKayitlari tablosuna yazılır.
        services.AddScoped<IBasvuruDenetimi, BasvuruDenetimi>();

        // Yönetim paneli istatistikleri (H4-K5 #41): gerçek başvurulardan hesaplanır.
        // SahteIstatistikServisi yalnız tasarım/test için duruyor.
        services.AddScoped<IIstatistikServisi, IstatistikServisi>();

        return services;
    }
}
