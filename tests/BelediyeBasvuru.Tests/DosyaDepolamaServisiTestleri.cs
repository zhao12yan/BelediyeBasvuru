
using BelediyeBasvuru.Infrastructure.Services;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace BelediyeBasvuru.Tests;

public class DosyaDepolamaServisiTestleri : IDisposable
{
    private readonly string _geciciDizin;
    private readonly DosyaDepolamaServisi _servis;

    public DosyaDepolamaServisiTestleri()
    {
        _geciciDizin = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_geciciDizin);

        var environment = new TestHostEnvironment
        {
            ContentRootPath = _geciciDizin
        };

        _servis = new DosyaDepolamaServisi(environment);
    }

    [Fact]
    public async Task GecerliPng_DosyayiKaydeder()
    {
        // PNG dosya imzası
        byte[] icerik =
        {
            137, 80, 78, 71, 13, 10, 26, 10
        };

        using var stream = new MemoryStream(icerik);

        var yol = await _servis.KaydetAsync(
            stream,
            "fotograf.png",
            "image/png",
            icerik.Length);

        Assert.EndsWith(".png", yol);

        var tamYol = Path.Combine(
            _geciciDizin,
            "App_Data",
            "Fotograflar",
            yol.Replace('/', Path.DirectorySeparatorChar));

        Assert.True(File.Exists(tamYol));
    }

    [Fact]
    public async Task DesteklenmeyenUzanti_DosyayiReddeder()
    {
        using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _servis.KaydetAsync(
                stream,
                "dosya.exe",
                "application/octet-stream",
                3));
    }

    [Fact]
    public async Task GecersizIcerikTuru_DosyayiReddeder()
    {
        using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _servis.KaydetAsync(
                stream,
                "fotograf.png",
                "text/plain",
                3));
    }

    [Fact]
    public async Task BesMbdenBuyukDosya_DosyayiReddeder()
    {
        using var stream = new MemoryStream();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _servis.KaydetAsync(
                stream,
                "fotograf.png",
                "image/png",
                5 * 1024 * 1024 + 1));
    }

    [Fact]
    public async Task GecersizDosyaYolu_SilmeyiReddeder()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _servis.SilAsync("../disarida.txt"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_geciciDizin))
            Directory.Delete(_geciciDizin, true);
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";

        public string ApplicationName { get; set; } = "BelediyeBasvuru.Tests";

        public string ContentRootPath { get; set; } = "";

        public IFileProvider ContentRootFileProvider { get; set; }
            = new NullFileProvider();
    }
}
