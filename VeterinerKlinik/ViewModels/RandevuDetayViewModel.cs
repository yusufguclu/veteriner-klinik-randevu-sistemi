using VeterinerKlinik.Models;

namespace VeterinerKlinik.ViewModels;

// Hekim ve admin randevu detay sayfası: randevunun kendisi + hayvanın önceki muayeneleri.
public class RandevuDetayViewModel
{
    public Randevu Randevu { get; set; } = null!;
    public List<Randevu> OncekiMuayeneler { get; set; } = [];
}
