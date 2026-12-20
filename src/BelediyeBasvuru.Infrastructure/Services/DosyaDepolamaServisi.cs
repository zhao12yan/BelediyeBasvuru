using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Processing;

using BelediyeBasvuru.Core.Interfaces;
using Microsoft.Extensions.Hosting;

namespace BelediyeBasvuru.Infrastructure.Services;

public class DosyaDepolamaServisi : IDosyaDepolamaServisi
{
    private const long MaksimumBoyut = 5 * 1024 * 1024;

    private readonly string _kokDizin;

    public DosyaDepolamaServisi(IHostEnvironment environment)
    {
        // wwwroot dışında dosya saklama dizini.
        _kokDizin = Path.Combine(
            environment.ContentRootPath,
            "App_Data",
            "Fotograflar");
    }

    public async Task<string> KaydetAsync(
        Stream dosya,
        string dosyaAdi,
        string icerikTuru,
        long dosyaBoyutu,
        CancellationToken cancellationToken = default)
    {
        if (dosyaBoyutu <= 0 || dosyaBoyutu > MaksimumBoyut)
            throw new InvalidOperationException("Dosya boyutu en fazla 5 MB olabilir.");

        var uzanti = Path.GetExtension(dosyaAdi).ToLowerInvariant();

        if (uzanti == ".jpeg") uzanti = ".jpg";
        var izinliTurler = new Dictionary<string, string>
        {
            [".jpg"] = "image/jpeg",
            [".png"] = "image/png",
            [".webp"] = "image/webp"
        };

        if (!izinliTurler.TryGetValue(uzanti, out var beklenenTur))
            throw new InvalidOperationException("Desteklenmeyen dosya uzantısı.");

        if (!string.Equals(icerikTuru, beklenenTur, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Dosya içerik türü geçersiz.");

        // Gerçek dosya boyutunu da kontrol et.
        using var memoryStream = new MemoryStream();
        var buffer = new byte[81920];
        int okunan;
        
        while ((okunan = await dosya.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (memoryStream.Length + okunan > MaksimumBoyut)
                throw new InvalidOperationException("Dosya boyutu 5 MB sınırını aşıyor.");

            await memoryStream.WriteAsync(
                buffer.AsMemory(0, okunan), cancellationToken);
        }

        if (memoryStream.Length != dosyaBoyutu)
            throw new InvalidOperationException("Dosya boyutu doğrulanamadı.");

        // Dosyanın gerçek formatını imzasından kontrol et.
        var icerik = memoryStream.ToArray();

        bool gecerliImza = uzanti switch
        {
            ".jpg" => icerik.Length >= 3 &&
                      icerik[0] == 0xFF &&
                      icerik[1] == 0xD8 &&
                      icerik[2] == 0xFF,

            ".png" => icerik.Length >= 8 &&
                      icerik.Take(8).SequenceEqual(
                          new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),

            ".webp" => icerik.Length >= 12 &&
                       System.Text.Encoding.ASCII.GetString(icerik, 0, 4) == "RIFF" &&
                       System.Text.Encoding.ASCII.GetString(icerik, 8, 4) == "WEBP",

            _ => false
        };

        if (!gecerliImza)
            throw new InvalidOperationException("Dosya gerçek bir görsel değil.");

        // Tek kareyi yeniden kodla. Yönü piksele uygula, GPS ve diğer üst verileri çıkar.
        try
        {
            var bilgi = Image.Identify(icerik);
            if ((long)bilgi.Width * bilgi.Height > 20000000)
                throw new InvalidOperationException("Fotoğraf en çok 20 megapiksel olabilir.");
            using var resim = Image.Load(new DecoderOptions { MaxFrames = 1 }, icerik);
            resim.Mutate(x => x.AutoOrient());
            resim.Metadata.ExifProfile = null;
            resim.Metadata.XmpProfile = null;
            resim.Metadata.IptcProfile = null;
            resim.Metadata.IccProfile = null;
            memoryStream.SetLength(0);
            IImageEncoder kodlayici = uzanti switch
            {
                ".jpg" => new SixLabors.ImageSharp.Formats.Jpeg.JpegEncoder { SkipMetadata = true },
                ".png" => new SixLabors.ImageSharp.Formats.Png.PngEncoder { SkipMetadata = true },
                _ => new SixLabors.ImageSharp.Formats.Webp.WebpEncoder { SkipMetadata = true }
            };
            await resim.SaveAsync(memoryStream, kodlayici, cancellationToken);
            if (memoryStream.Length > MaksimumBoyut)
                throw new InvalidOperationException("İşlenen fotoğraf 5 MB sınırını aşıyor.");
        }
        catch (Exception ex) when (ex is ImageFormatException or NotSupportedException or ArgumentException)
        {
            throw new InvalidOperationException("Fotoğraf okunamadı.", ex);
        }

        // Kullanıcının dosya adını kullanma; rastgele isim üret.
        var yeniDosyaAdi = $"{Guid.NewGuid():N}{uzanti}";

        var klasor = Path.Combine(
            _kokDizin,
            DateTime.UtcNow.ToString("yyyy"),
            DateTime.UtcNow.ToString("MM"));

        Directory.CreateDirectory(klasor);

        var tamYol = Path.Combine(klasor, yeniDosyaAdi);

        memoryStream.Position = 0;

        var fileStream = new FileStream(tamYol, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            await using (fileStream)
            {
                await memoryStream.CopyToAsync(fileStream, cancellationToken);
            }
        }
        catch
        {
            File.Delete(tamYol);
            throw;
        }

        // Veritabanında saklanacak göreli yol.
        return Path.GetRelativePath(_kokDizin, tamYol)
            .Replace('\\', '/');
    }

    public Task<Stream?> AcAsync(
        string dosyaYolu,
        CancellationToken cancellationToken = default)
    {
        var tamYol = GuvenliTamYol(dosyaYolu);

        Stream? akis = File.Exists(tamYol)
            ? new FileStream(tamYol, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true)
            : null;

        return Task.FromResult(akis);
    }

    public Task SilAsync(
        string dosyaYolu,
        CancellationToken cancellationToken = default)
    {
        var tamYol = GuvenliTamYol(dosyaYolu);

        if (File.Exists(tamYol))
            File.Delete(tamYol);

        return Task.CompletedTask;
    }

    /// <summary>Göreli yolu kök dizin altındaki tam yola çevirir; kökün dışına çıkan yolu (../) reddeder.</summary>
    private string GuvenliTamYol(string dosyaYolu)
    {
        if (string.IsNullOrWhiteSpace(dosyaYolu))
            throw new ArgumentException("Dosya yolu boş olamaz.");

        // Path traversal saldırılarını engelle.
        var tamYol = Path.GetFullPath(
            Path.Combine(_kokDizin, dosyaYolu.Replace('/', Path.DirectorySeparatorChar)));

        var kok = Path.GetFullPath(_kokDizin)
            .TrimEnd(Path.DirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        if (!tamYol.StartsWith(kok, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Geçersiz dosya yolu.");

        return tamYol;
    }
}
