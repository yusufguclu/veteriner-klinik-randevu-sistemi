using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.ViewModels;

// ViewModel: Bir EKRANIN ihtiyaç duyduğu veriyi taşıyan sınıf.
// NEDEN entity (Kullanici) yerine bunu kullanıyoruz?
//  - Formda olan alanlar (Sifre, BeniHatirla) veritabanında yok.
//  - Kullanici'da olup formda OLMAMASI gereken alanlar var (PasswordHash, Id...).
//    Entity'yi doğrudan forma bağlasaydık kötü niyetli biri bu alanları da gönderebilirdi
//    (buna "over-posting" denir).
public class GirisViewModel
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]   // View'da <input type="password"> üretir.
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }

    // Giriş yapmadan korumalı bir sayfaya gidildiyse, girişten sonra oraya geri dönmek için.
    public string? DonusUrl { get; set; }
}
