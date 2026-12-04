namespace BelediyeBasvuru.Core.Interfaces;

public interface IDosyaDepolamaServisi
{
    Task<string> KaydetAsync(
        Stream dosya,
        string dosyaAdi,
        string icerikTuru,
        long dosyaBoyutu,
        CancellationToken cancellationToken = default);

    Task SilAsync(
        string dosyaYolu,
        CancellationToken cancellationToken = default);
}