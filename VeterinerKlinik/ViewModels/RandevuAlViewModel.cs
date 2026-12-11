using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.ViewModels;

// "Randevu Al" sayfası. Sayfa iki adımlı:
//   1) GET formu: hayvan, hizmet, hekim, tarih seç -> "Uygun saatleri göster"
//   2) POST formu: listelenen boş saatlerden birini seç -> "Randevu talebi oluştur"
public class RandevuAlViewModel
{
    // --- Formdan gelen seçimler ---
    [Required(ErrorMessage = "Lütfen bir evcil hayvan seçin.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Lütfen bir hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Lütfen bir hekim seçin.")]
    [Display(Name = "Hekim")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Lütfen bir tarih seçin.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Lütfen listeden bir saat seçin.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }

    // --- Sadece ekranda göstermek için (formdan okunmaz, controller doldurur) ---
    public List<EvcilHayvan> Hayvanlar { get; set; } = [];
    public List<Hizmet> Hizmetler { get; set; } = [];
    public List<Veteriner> Hekimler { get; set; } = [];
    public List<TimeOnly> UygunSaatler { get; set; } = [];
    public Hizmet? SeciliHizmet { get; set; }

    // Hizmet + hekim + tarih seçildiyse saatler arandı demektir (2. adım gösterilir).
    public bool SaatlerArandi => HizmetId.HasValue && VeterinerId.HasValue && Tarih.HasValue;
}
