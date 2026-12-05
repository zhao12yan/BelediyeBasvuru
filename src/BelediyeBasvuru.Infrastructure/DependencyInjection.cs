
// IIstatistikServisi ve IDosyaDepolamaServisi sÃ¶zleÅŸmeleri iÃ§in.
using BelediyeBasvuru.Core.Interfaces;

// AppDbContext sÄ±nÄ±fÄ±nÄ± kullanmak iÃ§in.
using BelediyeBasvuru.Infrastructure.Data;

// Servislerin implementasyonlarÄ± iÃ§in.
using BelediyeBasvuru.Infrastructure.Services;

// UseSqlServer(...) metodu iÃ§in.
using Microsoft.EntityFrameworkCore;

// IConfiguration iÃ§in.
using Microsoft.Extensions.Configuration;

// IServiceCollection iÃ§in.
using Microsoft.Extensions.DependencyInjection;

namespace BelediyeBasvuru.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // VeritabanÄ± baÄŸlantÄ± dizesini al.
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "'ConnectionStrings:Default' baÄŸlantÄ± dizesi bulunamadÄ±.");

        // VeritabanÄ± servisi.
        services.AddDbContext<AppDbContext>(
            options => options.UseSqlServer(connectionString));

        // FotoÄŸraf ve dosya depolama servisi.
        services.AddScoped<IDosyaDepolamaServisi, DosyaDepolamaServisi>();

        // BaÅŸvuru servisi (H1-K3 sÃ¶zleÅŸmesi). ÅÄ°MDÄ°LÄ°K bellek iÃ§i: veriler uygulama kapanÄ±nca silinir.
        // KiÅŸi 3 (H2-K3 #30): EF Core ile gerÃ§ek servis yazÄ±lÄ±nca bu satÄ±r
        //   services.AddScoped<IBasvuruService, BasvuruService>();
        // olarak deÄŸiÅŸir; ekranlar (Web/Controllers/BasvuruController.cs) deÄŸiÅŸmez.
        services.AddScoped<IBasvuruService, BasvuruService>();

        // BaÅŸvuru denetim izi (H6-K1): oluÅŸturma ve durum deÄŸiÅŸiklikleri DenetimKayitlari tablosuna yazÄ±lÄ±r.
        services.AddScoped<IBasvuruDenetimi, BasvuruDenetimi>();

        // YÃ¶netim paneli istatistikleri (H4-K5 #41): gerÃ§ek baÅŸvurulardan hesaplanÄ±r.
        // SahteIstatistikServisi yalnÄ±z tasarÄ±m/test iÃ§in duruyor.
        services.AddScoped<IIstatistikServisi, IstatistikServisi>();

        return services;
    }
}
