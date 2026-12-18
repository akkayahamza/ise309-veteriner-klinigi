using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace VeterinerKlinigi.Models;

public record GirisFormu
{
    [Required, EmailAddress, Display(Name = "E-posta")] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password, ErrorMessage = "Geçerli bir parola yazın."), Display(Name = "Parola")]
    public string Parola { get; set; } = "";
}
public class HayvanFormu
{
    public int Id { get; set; }
    [Required, StringLength(60), Display(Name="Irk")] public string? Irk { get; set; }
    [Required, Range(0.01,1000), Display(Name="Kilo (kg)")] public double? Kilo { get; set; }
    [Required, StringLength(60), Display(Name = "Ad")] public string Ad { get; set; } = "";
    [Required, StringLength(40), Display(Name = "Tür")] public string Tur { get; set; } = "";
    [Required, Display(Name = "Doğum tarihi"), DataType(DataType.Date)] public DateOnly? DogumTarihi { get; set; }
}
public class RandevuFormu
{
    public int Id { get; set; }
    [Range(1, int.MaxValue), Display(Name = "Evcil hayvan")] public int EvcilHayvanId { get; set; }
    [Required, Display(Name = "Veteriner")] public string VeterinerId { get; set; } = "";
    [Required, Display(Name = "Tarih ve saat")] public DateTime? RandevuTarihi { get; set; }
    [Range(1,int.MaxValue), Display(Name="Hizmet")] public int HizmetId { get; set; } = 1;
    public SelectList? Hizmetler { get; set; }
    public SelectList? Hayvanlar { get; set; }
    public SelectList? Veterinerler { get; set; }
}
public class MuayeneFormu
{
    public int RandevuId { get; set; }
    [Required, StringLength(200), Display(Name = "Tanı")] public string Tani { get; set; } = "";
    [StringLength(1500), Display(Name = "Tedavi ve notlar")] public string? Notlar { get; set; }
}
