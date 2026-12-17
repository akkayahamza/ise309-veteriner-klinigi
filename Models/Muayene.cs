using System.ComponentModel.DataAnnotations;
namespace VeterinerKlinigi.Models;

public class Muayene
{
    public int Id { get; set; }
    public int RandevuId { get; set; }
    public Randevu? Randevu { get; set; }
    [Required, StringLength(200), Display(Name = "Tanı")]
    public string Tani { get; set; } = "";
    [StringLength(1500), Display(Name = "Tedavi ve notlar")]
    public string? Notlar { get; set; }
    public DateTime KayitUtc { get; set; } = DateTime.UtcNow;
}
