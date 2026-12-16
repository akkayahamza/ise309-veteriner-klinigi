namespace VeterinerKlinigi.Models;

public class Randevu
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }
    public DateTime RandevuTarihi { get; set; }
    public RandevuDurumu Durum { get; private set; } = RandevuDurumu.Bekliyor;

    public bool Onayla() => KararVer(RandevuDurumu.Onaylandi);

    public bool Reddet() => KararVer(RandevuDurumu.Reddedildi);

    private bool KararVer(RandevuDurumu yeniDurum)
    {
        if (Durum != RandevuDurumu.Bekliyor)
            return false;

        Durum = yeniDurum;
        return true;
    }
}

public enum RandevuDurumu
{
    Bekliyor,
    Onaylandi,
    Reddedildi
}
