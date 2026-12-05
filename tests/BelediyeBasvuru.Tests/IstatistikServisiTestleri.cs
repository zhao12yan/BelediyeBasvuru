using BelediyeBasvuru.Core.DTOs;
using BelediyeBasvuru.Core.Enums;
using BelediyeBasvuru.Core.Interfaces;
using BelediyeBasvuru.Infrastructure.Services;

namespace BelediyeBasvuru.Tests;

/// <summary>H4-K5 (#41): G1–G5 gerçek başvurulardan hesaplanır (IstatistikServisi).</summary>
public class IstatistikServisiTestleri
{
    private static BasvuruDetayDto Kayit(BasvuruDurumu durum, int kategori, DateTime olusturma) =>
        new() { Durum = durum, KategoriId = kategori, OlusturmaTarihi = olusturma };

    private sealed class SabitBasvurular(IReadOnlyList<BasvuruDetayDto> liste) : IBasvuruService
    {
        public List<BasvuruDetayDto> TumBasvurulariGetir() => liste.ToList();
        public int BasvuruOlustur(BasvuruOlusturDto dto) => throw new NotSupportedException();
        public BasvuruDetayDto? BasvuruGetirById(int id) => null;
        public BasvuruDetayDto? BasvuruGetirByTakipNo(string takipNo) => null;
        public IslemSonucu BasvuruDurumGuncelle(DurumGuncelleDto dto) => throw new NotSupportedException();
        public AnonimTakipSonucuDto? AnonimTakipSorgula(string takipNo, string telefonSon4Hane) => null;
        public SayfaliBasvuruSonucuDto KullaniciBasvurulariniGetir(string kullaniciId, BasvurularimFiltreDto? filtre = null)
            => new SayfaliBasvuruSonucuDto();
        public VatandasBasvuruDetayDto? VatandasBasvuruDetayGetir(int basvuruId, string kullaniciId) => null;
        public BasvuruDetayDto? YakinZamandaAyniBasvuru(string kullaniciId, string baslik, string aciklama, TimeSpan pencere) => null;
    }

    [Fact]
    public async Task OzetGetirAsync_GostergeleriGercekKayitlardanHesaplar()
    {
        var simdi = DateTime.UtcNow;
        var servis = new IstatistikServisi(new SabitBasvurular(
        [
            Kayit(BasvuruDurumu.Yeni, 1, simdi),
            Kayit(BasvuruDurumu.Atandi, 1, simdi),
            Kayit(BasvuruDurumu.Islemde, 2, simdi.AddDays(-1)),
            Kayit(BasvuruDurumu.Cozuldu, 3, simdi.AddDays(-2)),
            Kayit(BasvuruDurumu.Reddedildi, 5, simdi.AddDays(-30)),  // 7 günün dışında
        ]));

        var ozet = await servis.OzetGetirAsync();

        Assert.Equal(3, ozet.ToplamAcikBasvuru);                                         // G1
        Assert.Equal(ozet.HaftalikTrend[^1].Adet, ozet.BugunkuYeniBasvuru);              // G2
        Assert.Equal(Enum.GetNames<BasvuruDurumu>(), ozet.DurumDagilimi.Select(d => d.Durum)); // G3 tüm durumlar
        Assert.Equal(5, ozet.DurumDagilimi.Sum(d => d.Adet));
        Assert.Equal(2, ozet.KategoriDagilimi[0].Adet);                                  // G4: Fen İşleri
        Assert.Equal(5, ozet.KategoriDagilimi.Count);
        Assert.Equal(7, ozet.HaftalikTrend.Count);                                       // G5
        Assert.Equal(4, ozet.HaftalikTrend.Sum(g => g.Adet));
    }

    [Fact]
    public async Task OzetGetirAsync_KayitYokken_SifirlarDoner()
    {
        var ozet = await new IstatistikServisi(new SabitBasvurular([])).OzetGetirAsync();

        Assert.Equal(0, ozet.ToplamAcikBasvuru);
        Assert.Equal(0, ozet.BugunkuYeniBasvuru);
        Assert.All(ozet.HaftalikTrend, g => Assert.Equal(0, g.Adet));
    }
}