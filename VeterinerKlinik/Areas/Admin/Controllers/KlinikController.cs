using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Tek klinik olduğu için sadece "Düzenle" var (ekleme/silme yok).
public class KlinikController : AdminTemelController
{
    private readonly KlinikService _klinikService;

    public KlinikController(KlinikService klinikService) => _klinikService = klinikService;

    [HttpGet]
    public async Task<IActionResult> Duzenle() => View(await _klinikService.GetirAsync());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle([Bind("Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await _klinikService.GuncelleAsync(klinik);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Klinik bilgileri güncellendi.";
                return RedirectToAction("Index", "Panel");
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        return View(klinik);
    }
}
