using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// CRUD = Create (Ekle), Read (Index), Update (Duzenle), Delete (Sil)
// Her yazma işleminin iki action'ı var:
//   GET  -> formu göster       POST -> formu işle
public class HizmetController : AdminTemelController
{
    private readonly HizmetService _hizmetService;

    public HizmetController(HizmetService hizmetService) => _hizmetService = hizmetService;

    // READ: /Admin/Hizmet
    public async Task<IActionResult> Index() => View(await _hizmetService.ListeleAsync());

    // CREATE
    [HttpGet]
    public IActionResult Ekle() => View(new Hizmet { SureDakika = 30 });

    // Hizmet entity'sini doğrudan forma bağlıyoruz: hassas alanı yok, sadece Admin erişiyor.
    // [Bind]: formdan SADECE bu alanlar kabul edilir (over-posting koruması).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle([Bind("Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (!ModelState.IsValid) return View(hizmet);

        await _hizmetService.EkleAsync(hizmet);
        TempData["Mesaj"] = $"\"{hizmet.Ad}\" hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _hizmetService.GetirAsync(id);
        if (hizmet == null) return NotFound();   // 404
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        if (id != hizmet.Id) return BadRequest();   // Adresteki id ile formdaki id farklıysa: 400
        if (!ModelState.IsValid) return View(hizmet);

        var sonuc = await _hizmetService.GuncelleAsync(hizmet);
        if (!sonuc.Basarili) return NotFound();

        TempData["Mesaj"] = $"\"{hizmet.Ad}\" hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE: önce onay sayfası (GET), sonra gerçek silme (POST).
    // NEDEN silme GET ile yapılmaz? Bir link/arama motoru botu GET isteği atarsa veri silinirdi.
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await _hizmetService.GetirAsync(id);
        if (hizmet == null) return NotFound();
        return View(hizmet);
    }

    [HttpPost, ActionName("Sil")]   // URL yine /Admin/Hizmet/Sil, ama C#'ta aynı imzalı iki metod olamayacağı için adı farklı.
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sonuc = await _hizmetService.SilAsync(id);
        if (!sonuc.Basarili)
        {
            // İş kuralı ihlali (ör. randevusu var): onay sayfasını hata mesajıyla tekrar göster.
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            var hizmet = await _hizmetService.GetirAsync(id);
            if (hizmet == null) return NotFound();
            return View("Sil", hizmet);
        }
        TempData["Mesaj"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}
