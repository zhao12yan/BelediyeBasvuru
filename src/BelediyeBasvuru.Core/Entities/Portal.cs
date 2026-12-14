using System.ComponentModel.DataAnnotations;

namespace BelediyeBasvuru.Core.Entities;

public class Hizmet
{
    public int Id { get; set; }
    [MaxLength(100)] public string Ad { get; set; } = "";
    public int BirimId { get; set; }
    public Birim Birim { get; set; } = null!;
    public bool AktifMi { get; set; } = true;
    public int HedefGun { get; set; } = 7;
}

public class Duyuru
{
    public int Id { get; set; }
    [MaxLength(100)] public string Baslik { get; set; } = "";
    [MaxLength(4000)] public string Icerik { get; set; } = "";
    public bool Yayinda { get; set; }
    public DateTime TarihUtc { get; set; }
}

public class Bildirim
{
    public int Id { get; set; }
    public string KullaniciId { get; set; } = "";
    public int BasvuruId { get; set; }
    public Basvuru Basvuru { get; set; } = null!;
    public DateTime TarihUtc { get; set; } = DateTime.UtcNow;
    public bool Okundu { get; set; }
    public string Mesaj { get; set; } = "";
}
