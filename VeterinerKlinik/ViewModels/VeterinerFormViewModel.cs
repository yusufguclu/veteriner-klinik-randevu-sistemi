using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.ViewModels;

// Hekim ekleme/düzenleme formu.
// NEDEN Hizmet'teki gibi entity'yi doğrudan kullanmıyoruz? Bu formda entity'de olmayan şeyler var:
//  - hizmet onay kutuları (seçilen Id listesi + seçenekler),
//  - isteğe bağlı giriş hesabı için e-posta ve şifre.
public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(200)]
    [Display(Name = "Uzmanlık Alanları")]
    public string Uzmanlik { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20)]
    public string? Telefon { get; set; }

    // Formda işaretlenen onay kutularının değerleri (hizmet Id'leri) buraya dolar.
    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SeciliHizmetIdleri { get; set; } = new();

    // --- Giriş hesabı (isteğe bağlı) ---
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "Giriş E-postası")]
    public string? Email { get; set; }

    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    // --- Sadece ekranda göstermek için (formdan geri okunmaz) ---
    public List<Hizmet> TumHizmetler { get; set; } = new();
    public string? MevcutHesapEmail { get; set; }
}
