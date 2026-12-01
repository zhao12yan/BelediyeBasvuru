
using System.ComponentModel.DataAnnotations;

namespace BelediyeBasvuru.Web.Models;

public class PersonelOlusturViewModel
{
    public string? Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [MinLength(6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Birim seçmelisiniz.")]
    [Display(Name = "Birim")]
    public int? BirimId { get; set; }

    public string BirimAdi { get; set; } = string.Empty;

    [Display(Name = "Aktif")]
    public bool AktifMi { get; set; } = true;
}
