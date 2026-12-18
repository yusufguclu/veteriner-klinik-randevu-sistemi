using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

// Tek klinik üzerinde çalışıyoruz (ödev bunu kabul ediyor).
// Bu tabloda tek bir satır olacak: kliniğin bilgileri ve çalışma saatleri.
public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Klinik adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(250, ErrorMessage = "Adres en fazla 250 karakter olabilir.")]
    public string? Adres { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    public string? Telefon { get; set; }

    // TimeOnly: sadece saat (tarih yok). SQL Server'da "time" tipine dönüşür.
    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; }

    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; }
}
