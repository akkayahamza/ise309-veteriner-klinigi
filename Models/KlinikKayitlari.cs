using System.ComponentModel.DataAnnotations;
namespace VeterinerKlinigi.Models;

public sealed class Hizmet
{
    public int Id { get; set; }
    [Required, StringLength(80)] public string Ad { get; set; } = "";
    [Range(5,180), Display(Name="Süre (dk)")] public int Sure { get; set; } = 30;
    [Range(0,100000), Display(Name="Ücret (TL)")] public decimal Ucret { get; set; }
}
public sealed class KlinikSaatleri
{
    public int Id { get; set; } = 1;
    [Range(0,1439), Display(Name="Açılış")] public int Baslangic { get; set; } = 540;
    [Range(1,1440), Display(Name="Kapanış")] public int Bitis { get; set; } = 1020;
}
public sealed class HekimProfili
{
    public string VeterinerId { get; set; } = "";
    [Required, StringLength(100)] public string Ad { get; set; } = "";
    [Required, StringLength(160), Display(Name="Uzmanlık")] public string Uzmanlik { get; set; } = "";
}
public sealed class HekimHizmeti
{
    public string VeterinerId { get; set; } = "";
    public int HizmetId { get; set; }
}
public sealed class HekimSaati
{
    public string VeterinerId { get; set; } = "";
    public int Gun { get; set; }
    public int Baslangic { get; set; }
    public int Bitis { get; set; }
}
public sealed class AsiKaydi
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }
    [Required, StringLength(100), Display(Name="Aşı adı")] public string Ad { get; set; } = "";
    [Required, DataType(DataType.Date), Display(Name="Uygulama tarihi")] public DateOnly? YapildigiTarih { get; set; }
    [Required, DataType(DataType.Date), Display(Name="Sonraki doz")] public DateOnly? SonrakiDoz { get; set; }
}
public sealed class HekimFormu
{
    public string VeterinerId { get; set; } = "";
    public string? Email { get; set; }
    [Required, StringLength(100), Display(Name="Hekim adı")] public string Ad { get; set; } = "";
    [Required, StringLength(160), Display(Name="Uzmanlık")] public string Uzmanlik { get; set; } = "";
    public List<int> Hizmetler { get; set; } = [];
    public List<HekimGunFormu> Gunler { get; set; } = [];
    public List<Hizmet> Katalog { get; set; } = [];
}
public sealed class HekimGunFormu
{
    public bool Acik { get; set; } = true;
    public TimeOnly Baslangic { get; set; } = new(9,0);
    public TimeOnly Bitis { get; set; } = new(17,0);
}
