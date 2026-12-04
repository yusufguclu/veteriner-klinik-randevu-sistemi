using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.ViewModels;

// Hekim detay sayfasındaki "çalışma saati ekle" formu.
public class MusaitlikEkleViewModel
{
    public int VeterinerId { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly? BaslangicSaati { get; set; }

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş")]
    public TimeOnly? BitisSaati { get; set; }
}
