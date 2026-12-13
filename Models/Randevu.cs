namespace VeterinerKlinigi.Models;

public class Randevu
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public DateTime RandevuTarihi { get; set; }
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;
}

public enum RandevuDurumu
{
    Bekliyor,
    Onaylandi,
    Reddedildi
}
