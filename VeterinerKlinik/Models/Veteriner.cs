using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    // Örn: "Küçük Hayvan, Cerrahi". Basit tutmak için metin olarak saklıyoruz.
    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(200)]
    [Display(Name = "Uzmanlık Alanları")]
    public string Uzmanlik { get; set; } = string.Empty;

    [StringLength(20)]
    public string? Telefon { get; set; }

    // Veterinerin sisteme giriş yapacağı hesap (Foreign Key -> AspNetUsers.Id).
    // Identity'de kullanıcı Id'si string (GUID) olduğu için string.
    // Boş olabilir: önce hekim kaydı açılır, hesabı sonra bağlanır.
    public string? KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    // Çoka-çok: hekimin verebildiği hizmetler. EF ara tabloyu (HizmetVeteriner) kendisi oluşturur.
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    // Bire-çok: hekimin haftalık çalışma saatleri ve randevuları.
    public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
