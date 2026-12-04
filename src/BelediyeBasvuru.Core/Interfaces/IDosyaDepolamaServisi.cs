namespace BelediyeBasvuru.Core.Interfaces;

public interface IDosyaDepolamaServisi
{
    Task<string> KaydetAsync(
        Stream dosya,
        string dosyaAdi,
        string icerikTuru,
        long dosyaBoyutu,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// KaydetAsync'in döndürdüğü göreli yoldaki dosyayı okumak için açar; dosya yoksa null.
    /// Yetki kontrolü ÇAĞIRANIN işidir (BasvuruController.Fotograf → ErisimKurallari).
    /// </summary>
    Task<Stream?> AcAsync(
        string dosyaYolu,
        CancellationToken cancellationToken = default);

    Task SilAsync(
        string dosyaYolu,
        CancellationToken cancellationToken = default);
}
