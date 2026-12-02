using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Models;

// Sisteme giriş yapan herkes (Admin, Veteriner, Üye) bir Kullanici'dir.
// IdentityUser'dan KALITIM alır: Email, PasswordHash, UserName, PhoneNumber gibi
// alanlar hazır gelir; biz sadece eksik olan "AdSoyad"ı ekliyoruz.
// Hangi rolde olduğu ayrı bir tabloda (AspNetUserRoles) tutulur (Gün 3).
public class Kullanici : IdentityUser
{
    public string AdSoyad { get; set; } = string.Empty;

    // Navigation property: bu kullanıcının sahip olduğu hayvanlar (bire-çok).
    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
}
