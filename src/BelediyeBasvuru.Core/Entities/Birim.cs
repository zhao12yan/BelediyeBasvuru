namespace BelediyeBasvuru.Core.Entities;

public class Birim
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string? Aciklama { get; set; }

    public bool AktifMi { get; set; } = true;

    public ICollection<Kullanici> Personeller { get; set; }
        = new List<Kullanici>();
}