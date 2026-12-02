using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

// Hekimin haftalık çalışma programındaki bir satır.
// Örn: Pazartesi 09:00 - 17:00. Hayvan sahipleri yalnızca bu aralıklara randevu alabilir.
public class Musaitlik
{
    public int Id { get; set; }

    // Foreign Key + navigation property ikilisi: "bu satır hangi hekime ait?"
    public int VeterinerId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;   // null! -> "EF bunu dolduracak, null olmayacak" demek.

    // DayOfWeek: .NET'in hazır enum'u (Sunday=0, Monday=1 ... Saturday=6).
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly BaslangicSaati { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly BitisSaati { get; set; }
}
