using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

// /Asistan  -> Üyenin yapay zekâ asistanını (MCP istemcisini) bağlaması için erişim anahtarı (token) sayfası.
// (Controller adı "Mcp" değil: /mcp adresi MCP sunucusunun kendisine ayrıldı; adresler büyük/küçük harf duyarsız.)
//
// Akış: Üye sitede ÇEREZLE giriş yapmış durumda -> "Anahtar oluştur" der -> biz onun Id'siyle imzalı
// bir JWT üretip ekranda BİR KEZ gösteririz -> üye bunu MCP istemcisine yapıştırır.
// Token veritabanına kaydedilmez; geçerliliği imza + son kullanma tarihiyle kontrol edilir.
public class AsistanController : UyeTemelController
{
    private readonly TokenService _tokenService;

    public AsistanController(TokenService tokenService) => _tokenService = tokenService;

    public IActionResult Index() => View();

    // POST: token üretmek bir "işlem"dir (yeni bir yetki belgesi verir) -> GET değil POST + anti-forgery.
    // Böylece başka bir site, kullanıcının tarayıcısına gizlice token ürettiremez (CSRF).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult AnahtarOlustur()
    {
        // Kimlik bilgileri formdan DEĞİL, imzalı giriş çerezinden (User) alınır.
        var (token, bitis) = _tokenService.Olustur(KullaniciId, User.Identity!.Name!, [Roller.Uye]);
        ViewBag.Token = token;
        ViewBag.Bitis = bitis;
        return View("Index");
    }
}
