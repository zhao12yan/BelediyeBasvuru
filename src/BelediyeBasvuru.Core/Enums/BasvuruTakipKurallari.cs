using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BelediyeBasvuru.Core.DTOs;

namespace BelediyeBasvuru.Core.Enums
{
    /// <summary>
    /// H4-K3 (#39): Anonim güvenli takip sorgusu (Takip No + Telefon son 4 hane),
    /// KVKK veri minimizasyonu ve "Başvurularım" sahiplik/sayfalama/filtreleme kuralları.
    /// </summary>
    public static class BasvuruTakipKurallari
    {
        public const int VarsayilanSayfaBoyutu = 10;
        public const int MaksimumSayfaBoyutu = 50;

        // Sözleşmedeki resmi takip numarası formatı: BLD-YYYY-XXXXXX-X
        private static readonly Regex TakipNoRegex =
            new(@"^BLD-\d{4}-\d{6}-[A-Z0-9]$", RegexOptions.Compiled);

        /// <summary>
        /// Takip numarasının boş olmadığını ve BLD-YYYY-XXXXXX-X formatına uyduğunu doğrular.
        /// </summary>
        public static (bool Gecerli, string TemizTakipNo, string HataMesaji) TakipNoDogrula(string? takipNo)
        {
            if (string.IsNullOrWhiteSpace(takipNo))
                return (false, string.Empty, "Takip numarası zorunludur.");

            var temiz = takipNo.Trim().ToUpperInvariant();

            if (!TakipNoRegex.IsMatch(temiz))
                return (false, temiz, "Geçersiz takip numarası formatı. Beklenen format: BLD-YYYY-XXXXXX-X");

            return (true, temiz, string.Empty);
        }

        /// <summary>
        /// Kayıtlı telefon numarasındaki boşluk/tire gibi karakterleri ayıklayarak
        /// son 4 rakamının kullanıcının girdiği 4 hane ile eşleşip eşleşmediğini kontrol eder.
        /// </summary>
        public static bool TelefonSon4HaneDogrula(string? kayitliTelefon, string? girilenSon4Hane)
        {
            if (string.IsNullOrWhiteSpace(kayitliTelefon) || string.IsNullOrWhiteSpace(girilenSon4Hane))
                return false;

            var temizGirilen = girilenSon4Hane.Trim();
            if (temizGirilen.Length != 4 || !temizGirilen.All(char.IsDigit))
                return false;

            var sadeceRakamTelefon = new string(kayitliTelefon.Where(char.IsDigit).ToArray());
            if (sadeceRakamTelefon.Length < 4)
                return false;

            return sadeceRakamTelefon.EndsWith(temizGirilen, StringComparison.Ordinal);
        }

        /// <summary>
        /// Anonim takip sorgusunda kişisel verileri (TC, ad-soyad, açık adres, koordinat)
        /// tamamen dışarıda bırakarak en az veri ilkesine uygun özet model üretir.
        /// </summary>
        public static AnonimTakipSonucuDto AnonimSonucaDonustur(
            BasvuruDetayDto basvuru,
            IEnumerable<BasvuruHareketDto>? hareketler = null)
        {
            ArgumentNullException.ThrowIfNull(basvuru);

            return new AnonimTakipSonucuDto
            {
                TakipNo = basvuru.TakipNo,
                Konu = basvuru.Konu,
                KategoriId = basvuru.KategoriId,
                BirimId = basvuru.BirimId,
                Durum = basvuru.Durum,
                OlusturmaTarihi = basvuru.OlusturmaTarihi,
                GuncellemeTarihi = basvuru.GuncellemeTarihi,
                DurumGecmisi = hareketler?
                    .OrderBy(h => h.IslemTarihi)
                    .ToList() ?? new List<BasvuruHareketDto>()
            };
        }

        /// <summary>
        /// Sahiplik kontrolü (IDOR koruması): Oturumdaki vatandaşın T.C. Kimlik Numarası
        /// ile başvurunun sahibinin T.C. Kimlik Numarası birebir eşleşmelidir.
        /// </summary>
        public static bool SahiplikDogrula(string? oturumTcKimlikNo, string? basvuruTcKimlikNo)
        {
            if (string.IsNullOrWhiteSpace(oturumTcKimlikNo) || string.IsNullOrWhiteSpace(basvuruTcKimlikNo))
                return false;

            return string.Equals(
                oturumTcKimlikNo.Trim(),
                basvuruTcKimlikNo.Trim(),
                StringComparison.Ordinal);
        }

        /// <summary>
        /// Vatandaşın yalnızca kendisine ait başvuruları durum ve tarih aralığına göre filtreler
        /// ve güvenli sınırlar içinde sayfalar.
        /// </summary>
        public static SayfaliBasvuruSonucuDto BasvurularimFiltreleVeSayfala(
            IEnumerable<BasvuruDetayDto>? tumBasvurular,
            string? oturumTcKimlikNo,
            BasvurularimFiltreDto? filtre)
        {
            filtre ??= new BasvurularimFiltreDto();

            var gecerliSayfa = filtre.Sayfa < 1 ? 1 : filtre.Sayfa;
            var gecerliBoyut = filtre.SayfaBoyutu < 1
                ? VarsayilanSayfaBoyutu
                : Math.Min(filtre.SayfaBoyutu, MaksimumSayfaBoyutu);

            if (tumBasvurular == null || string.IsNullOrWhiteSpace(oturumTcKimlikNo))
            {
                return new SayfaliBasvuruSonucuDto
                {
                    Sayfa = gecerliSayfa,
                    SayfaBoyutu = gecerliBoyut
                };
            }

            var sorgu = tumBasvurular
                .Where(b => SahiplikDogrula(oturumTcKimlikNo, b.TcKimlikNo));

            if (filtre.Durum.HasValue)
                sorgu = sorgu.Where(b => b.Durum == filtre.Durum.Value);

            if (filtre.BaslangicTarihi.HasValue)
                sorgu = sorgu.Where(b => b.OlusturmaTarihi >= filtre.BaslangicTarihi.Value);

            if (filtre.BitisTarihi.HasValue)
                sorgu = sorgu.Where(b => b.OlusturmaTarihi <= filtre.BitisTarihi.Value);

            var siraliListe = sorgu
                .OrderByDescending(b => b.OlusturmaTarihi)
                .ThenByDescending(b => b.Id)
                .ToList();

            var toplamKayit = siraliListe.Count;
            var sayfaliKayitlar = siraliListe
                .Skip((gecerliSayfa - 1) * gecerliBoyut)
                .Take(gecerliBoyut)
                .ToList();

            return new SayfaliBasvuruSonucuDto
            {
                Kayitlar = sayfaliKayitlar,
                ToplamKayit = toplamKayit,
                Sayfa = gecerliSayfa,
                SayfaBoyutu = gecerliBoyut
            };
        }
    }
}