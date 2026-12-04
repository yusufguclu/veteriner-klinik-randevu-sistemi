using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// /Admin  ->  admin paneli ana sayfası (özet sayılar)
public class PanelController : AdminTemelController
{
    private readonly KlinikService _klinikService;

    public PanelController(KlinikService klinikService) => _klinikService = klinikService;

    public async Task<IActionResult> Index()
    {
        var ozet = await _klinikService.OzetAsync();
        // ViewBag: controller'dan view'a küçük veriler taşımanın hızlı yolu (tip güvenliği yok).
        ViewBag.Ozet = ozet;
        ViewBag.Klinik = await _klinikService.GetirAsync();
        return View();
    }
}
