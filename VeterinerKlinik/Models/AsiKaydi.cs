using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;   // Kuduz, Karma, İç-Dış Parazit...

    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly YapildigiTarih { get; set; }

    // Boş olabilir: bazı aşıların tekrar dozu yoktur.
    // "Pamuk'un bir sonraki aşısı ne zaman?" sorusunun cevabı bu alandan gelecek (MCP, Gün 9).
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }
}
