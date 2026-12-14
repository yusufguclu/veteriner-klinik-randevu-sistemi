using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// Randevu listesindeki filtre seçenekleri. Hepsi isteğe bağlı (null = o filtre yok).
// Liste sayfasının adresinden gelir: /Admin/Randevu?Durum=Bekliyor&VeterinerId=2&Baslangic=2026-12-14
// Gün 8'de REST API de aynı sınıfı kullanacak.
public class RandevuFiltresi
{
    public RandevuDurumu? Durum { get; set; }
    public int? VeterinerId { get; set; }
    public DateOnly? Baslangic { get; set; }   // bu tarihten (dahil)
    public DateOnly? Bitis { get; set; }       // bu tarihe kadar (dahil)
}
