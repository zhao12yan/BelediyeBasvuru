using Microsoft.AspNetCore.Identity;

namespace BelediyeBasvuru.Core.Entities;

/// <summary>
/// Sistemdeki vatandaş, birim personeli ve yöneticileri temsil eder.
/// </summary>
public class Kullanici : IdentityUser
{
    public string AdSoyad { get; set; } = string.Empty;

    // Personelin bağlı olduğu birim
    public int? BirimId { get; set; }
    public Birim? Birim { get; set; }

    // Kullanıcının aktiflik durumu
    public bool AktifMi { get; set; } = true;
}