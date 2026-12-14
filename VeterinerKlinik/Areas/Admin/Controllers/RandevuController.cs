using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Admin: tüm randevular (filtreli liste), detay, onay/red ve kalıcı silme.
// Hekim panelindekiyle AYNI servis metodlarını adminMi = true ile çağırır.
public class RandevuController : AdminTemelController
{
    private readonly RandevuService _randevuService;
    private readonly VeterinerService _veterinerService;

    private const bool AdminMi = true;
    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public RandevuController(RandevuService randevuService, VeterinerService veterinerService)
    {
        _randevuService = randevuService;
        _veterinerService = veterinerService;
    }

    public async Task<IActionResult> Index([FromQuery] RandevuFiltresi filtre)
    {
        ViewBag.Filtre = filtre;
        ViewData["Hekimler"] = await _veterinerService.ListeleAsync();   // filtre formundaki hekim seçimi için
        return View(await _randevuService.YonetimListesiAsync(filtre, KullaniciId, AdminMi));
    }

    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await _randevuService.YonetimDetayAsync(id, KullaniciId, AdminMi);
        if (randevu == null) return NotFound();
        return View(new RandevuDetayViewModel
        {
            Randevu = randevu,
            OncekiMuayeneler = await _randevuService.OncekiMuayenelerAsync(randevu.EvcilHayvanId, randevu.Id)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id) =>
        SonucaGoreYonlendir(await _randevuService.OnaylaAsync(id, KullaniciId, AdminMi), id, "Randevu onaylandı.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id) =>
        SonucaGoreYonlendir(await _randevuService.ReddetAsync(id, KullaniciId, AdminMi), id, "Randevu reddedildi.");

    // DELETE: önce onay sayfası (GET), sonra kalıcı silme (POST). Day 4'teki desenin aynısı.
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var randevu = await _randevuService.YonetimDetayAsync(id, KullaniciId, AdminMi);
        if (randevu == null) return NotFound();
        return View(randevu);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sonuc = await _randevuService.SilAsync(id);
        if (sonuc.KayitYok) return NotFound();
        TempData["Mesaj"] = "Randevu kalıcı olarak silindi.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult SonucaGoreYonlendir(IslemSonucu sonuc, int id, string basariMesaji)
    {
        if (sonuc.KayitYok) return NotFound();
        if (sonuc.Basarili) TempData["Mesaj"] = basariMesaji;
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Detay), new { id });
    }
}
