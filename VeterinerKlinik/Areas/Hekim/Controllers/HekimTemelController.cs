using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Hekim.Controllers;

// Hekim (veteriner) panelinin ortak atası: /Hekim/...
// NOT: Area'nın adı "Veteriner" değil "Hekim". Çünkü area adı namespace'e de girer
// (VeterinerKlinik.Areas.Veteriner...) ve o zaman C# "Veteriner" kelimesini model sınıfı yerine
// namespace sanırdı. Farklı bir ad seçerek bu karışıklıktan kaçındık.
[Area("Hekim")]
[Authorize(Roles = Roller.Veteriner)]
public abstract class HekimTemelController : Controller
{
    // Giriş yapan hekimin kullanıcı Id'si (çerezdeki claim'den; UyeTemelController ile aynı mantık).
    protected string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
}
