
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

        // Yönetim paneli istatistik servisi.
        services.AddScoped<IIstatistikServisi, SahteIstatistikServisi>();

        return services;
    }
}
