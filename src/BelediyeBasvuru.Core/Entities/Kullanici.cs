using Microsoft.AspNetCore.Identity;

namespace BelediyeBasvuru.Core.Entities;

/// <summary>
/// Sistemdeki vatandaş, birim personeli ve yöneticileri temsil eder.
/// </summary>
public class Kullanici : IdentityUser
{
    public string AdSoyad { get; set; } = string.Empty;

    // Hesap Yönetimi (K1): yönetici hesabı devre dışı bırakabilir; pasif hesap giriş yapamaz.
    // Not: "aktiflik" için ayrı bir AktifMi alanı tutulmaz; tek kaynak bu alandır.
    public bool PasifMi { get; set; }

    // H2-K1 / H1-K4: Birim personelinin bağlı olduğu birim. Vatandaş ve yöneticide null.
    // Yetki kuralı: personel yalnızca bu birimdeki başvurulara erişir (bkz. docs/tasarim/kimlik-yetki.md).
    public int? BirimId { get; set; }
    public Birim? Birim { get; set; }
}
