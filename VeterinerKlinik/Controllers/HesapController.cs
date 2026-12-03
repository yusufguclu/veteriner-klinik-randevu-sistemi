using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Üyelik işlemleri: /Hesap/Kayit, /Hesap/Giris, /Hesap/Cikis
public class HesapController : Controller
{
    // UserManager: kullanıcı oluşturma, role ekleme, şifre kontrolü.
    // SignInManager: oturum açma/kapama (tarayıcıya kimlik çerezi yazma/silme).
    // İkisini de kendimiz "new"lemiyoruz; Program.cs'teki AddIdentity sayesinde
    // DI konteyneri constructor'a veriyor (Dependency Injection).
    private readonly UserManager<Kullanici> _kullaniciYonetici;
    private readonly SignInManager<Kullanici> _girisYonetici;

    public HesapController(UserManager<Kullanici> kullaniciYonetici, SignInManager<Kullanici> girisYonetici)
    {
        _kullaniciYonetici = kullaniciYonetici;
        _girisYonetici = girisYonetici;
    }

    // ---------------- KAYIT ----------------
    // GET: boş formu göster.
    [HttpGet]
    public IActionResult Kayit() => View();

    // POST: form gönderildi.
    [HttpPost]
    [ValidateAntiForgeryToken]   // CSRF koruması: form gerçekten bizim sitemizden mi geldi?
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        // SUNUCU TARAFI DOĞRULAMA: [Required], [EmailAddress] vb. kurallar burada kontrol edilir.
        // JavaScript kapalı olsa ya da biri isteği elle gönderse bile bu kontrol atlanamaz.
        if (!ModelState.IsValid)
            return View(model);   // Hatalarla birlikte formu geri göster (girilen değerler kaybolmaz).

        var kullanici = new Kullanici
        {
            UserName = model.Email,   // Giriş e-posta ile yapılacağı için kullanıcı adı = e-posta.
            Email = model.Email,
            AdSoyad = model.AdSoyad,
            PhoneNumber = model.Telefon
        };

        // Şifre burada HASH'lenir; veritabanına asla düz metin yazılmaz.
        var sonuc = await _kullaniciYonetici.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            // Örn: "bu e-posta zaten kayıtlı". Identity'nin hatalarını forma ekliyoruz.
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, TurkceHata(hata));
            return View(model);
        }

        // Kayıt sayfasından gelen herkes "Uye" (hayvan sahibi) rolündedir.
        // Admin ve Veteriner hesaplarını ancak Admin oluşturabilir (Gün 4).
        await _kullaniciYonetici.AddToRoleAsync(kullanici, Roller.Uye);

        await _girisYonetici.SignInAsync(kullanici, isPersistent: false);
        TempData["Mesaj"] = $"Hoş geldiniz {kullanici.AdSoyad}! Kaydınız oluşturuldu.";
        // Post-Redirect-Get: POST'tan sonra yönlendiriyoruz ki sayfa yenilenince form tekrar gönderilmesin.
        return RedirectToAction("Index", "Home");
    }

    // ---------------- GİRİŞ ----------------
    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        // returnUrl: [Authorize] olan bir sayfaya giriş yapmadan gidilince
        // ASP.NET Core buraya ?ReturnUrl=/gidilmek/istenen/sayfa ekler.
        return View(new GirisViewModel { DonusUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        // Şifreyi kontrol eder; doğruysa tarayıcıya kimlik çerezi (cookie) yazar.
        // BeniHatirla = true ise çerez tarayıcı kapansa da silinmez.
        var sonuc = await _girisYonetici.PasswordSignInAsync(
            model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);

        if (!sonuc.Succeeded)
        {
            // Güvenlik: "e-posta yok" mu "şifre yanlış" mı söylemiyoruz;
            // söylersek saldırgan hangi e-postaların kayıtlı olduğunu öğrenir.
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        // AÇIK YÖNLENDİRME (open redirect) koruması: DonusUrl sadece KENDİ sitemizin
        // bir adresi ise oraya gideriz. Yoksa biri ?ReturnUrl=https://kotu-site.com
        // vererek kullanıcıyı giriş sonrası sahte bir siteye gönderebilirdi.
        if (!string.IsNullOrEmpty(model.DonusUrl) && Url.IsLocalUrl(model.DonusUrl))
            return Redirect(model.DonusUrl);

        return RedirectToAction("Index", "Home");
    }

    // ---------------- ÇIKIŞ ----------------
    // Çıkış POST ile yapılır (GET olsaydı başka bir site <img src="/Hesap/Cikis">
    // koyarak kullanıcının oturumunu habersizce kapatabilirdi).
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Cikis()
    {
        await _girisYonetici.SignOutAsync();   // Kimlik çerezini siler.
        return RedirectToAction("Index", "Home");
    }

    // Giriş yapmış ama rolü yetmeyen kullanıcı (ör. Üye, admin sayfasına giderse) buraya gelir.
    [HttpGet]
    public IActionResult ErisimEngellendi() => View();

    // Identity'nin İngilizce hata mesajlarının sık görülenlerini Türkçeleştirir.
    private static string TurkceHata(IdentityError hata) => hata.Code switch
    {
        "DuplicateUserName" or "DuplicateEmail" => "Bu e-posta adresi zaten kayıtlı.",
        "InvalidEmail" => "Geçersiz e-posta adresi.",
        "PasswordTooShort" => "Şifre çok kısa.",
        _ => hata.Description
    };
}
