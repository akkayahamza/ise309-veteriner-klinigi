using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class EvcilHayvan
{
    public int Id { get; set; }
    public string SahipId { get; set; } = "";
    [Required, StringLength(60), Display(Name = "Ad")]
    public string Ad { get; set; } = "";
    [Required, StringLength(40), Display(Name = "Tür")]
    public string Tur { get; set; } = "";
    [DataType(DataType.Date), Display(Name = "Doğum tarihi")]
    public DateOnly? DogumTarihi { get; set; }
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
