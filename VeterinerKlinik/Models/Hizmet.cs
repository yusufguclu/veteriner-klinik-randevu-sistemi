using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinik.Models;

// Klinikte verilen hizmet: Muayene, Aşı, Kısırlaştırma, Diş Temizliği...
// Süre, randevu çakışma hesabında kullanılacak (Gün 6).
public class Hizmet
{
    public int Id { get; set; }   // "Id" adlı int alan -> EF otomatik Primary Key + IDENTITY yapar.

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Hizmet adı 2-100 karakter olmalıdır.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }   // "?" -> boş bırakılabilir (veritabanında NULL olabilir).

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    // Para için double değil decimal kullanılır (ondalık yuvarlama hatası olmasın).
    // Precision(10,2): toplam 10 basamak, virgülden sonra 2 basamak -> decimal(10,2)
    [Precision(10, 2)]
    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 arasında olmalıdır.")]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    // Çoka-çok: bir hizmeti birden çok veteriner verebilir.
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
