using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

// Üye (hayvan sahibi) sayfalarının ortak atası. AdminTemelController ile aynı fikir:
// [Authorize] bir kez burada yazılır, bundan türeyen tüm controller'lara miras kalır.
[Authorize(Roles = Roller.Uye)]
public abstract class UyeTemelController : Controller
{
    // Giriş yapan kullanıcının Id'si.
    // NEREDEN geliyor? Giriş yapınca Identity, kullanıcının Id'sini bir "claim" (iddia/bilgi)
    // olarak çereze yazar: ClaimTypes.NameIdentifier. Çerez sunucunun gizli anahtarıyla
    // imzalı + şifreli olduğu için kullanıcı bu değeri DEĞİŞTİREMEZ.
    // Bu yüzden sahiplik kontrolünde id'yi her zaman BURADAN alırız, formdan veya adresten ASLA.
    protected string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
}
