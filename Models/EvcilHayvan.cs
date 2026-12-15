using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required]
    [StringLength(60)]
    public string Ad { get; set; } = string.Empty;

    [Required]
    [StringLength(40)]
    public string Tur { get; set; } = string.Empty;

    public DateOnly? DogumTarihi { get; set; }

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
