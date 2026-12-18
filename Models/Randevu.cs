using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models;

public class Randevu
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }
    public string VeterinerId { get; set; } = "";
    public IdentityUser? Veteriner { get; set; }
    public int? HizmetId { get; set; }
    public string HizmetAdi { get; set; } = "Genel muayene";
    public int SureDakika { get; set; } = 30;
    public decimal Ucret { get; set; }
    public DateTime RandevuTarihi { get; set; }
    public RandevuDurumu Durum { get; private set; } = RandevuDurumu.Bekliyor;
    public Muayene? Muayene { get; set; }
    public bool Onayla() => KararVer(RandevuDurumu.Onaylandi);
    public bool Reddet() => KararVer(RandevuDurumu.Reddedildi);
    public bool Tamamlanabilir(DateTime simdi) =>
        Durum == RandevuDurumu.Onaylandi && RandevuTarihi.AddMinutes(SureDakika) <= simdi;
    public bool Tamamla(DateTime simdi)
    {
        if (!Tamamlanabilir(simdi)) return false;
        Durum = RandevuDurumu.Tamamlandi;
        return true;
    }
    private bool KararVer(RandevuDurumu yeniDurum)
    {
        if (Durum != RandevuDurumu.Bekliyor) return false;
        Durum = yeniDurum;
        return true;
    }
}
public enum RandevuDurumu { Bekliyor, Onaylandi, Reddedildi, Tamamlandi }
