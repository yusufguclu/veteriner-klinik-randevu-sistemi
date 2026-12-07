using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinik.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;      // Kedi, Köpek, Kuş...

    [StringLength(50)]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    // DateOnly: sadece tarih (saat yok). SQL Server'da "date" tipine dönüşür.
    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Precision(5, 2)]
    [Range(0.01, 200, ErrorMessage = "Kilo 0.01 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    // İsteğe bağlı fotoğraf: dosyanın kendisi wwwroot'ta, burada sadece yolu tutulur.
    [StringLength(260)]
    public string? FotografYolu { get; set; }

    // SAHİPLİK: Bu alan sayesinde "bu hayvan kimin?" sorusunu cevaplıyoruz.
    // EvcilHayvanService'teki her sorguda "SahipId == girişYapanKullanıcı" şartı var (IDOR koruması).
    public string SahipId { get; set; } = string.Empty;
    public Kullanici Sahip { get; set; } = null!;

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();

    // Yaşı ekranda göstermek için. Bu bir METOD olduğu için EF veritabanında sütun oluşturmaz;
    // yaş saklanmaz çünkü her gün değişir, doğum tarihinden HESAPLANIR.
    public string YasMetni()
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        int ay = (bugun.Year - DogumTarihi.Year) * 12 + bugun.Month - DogumTarihi.Month;
        if (bugun.Day < DogumTarihi.Day) ay--;   // ayın günü henüz gelmediyse tam ay dolmamıştır
        if (ay < 1) return "1 aylıktan küçük";
        return ay < 12 ? $"{ay} aylık" : $"{ay / 12} yaşında";
    }
}
