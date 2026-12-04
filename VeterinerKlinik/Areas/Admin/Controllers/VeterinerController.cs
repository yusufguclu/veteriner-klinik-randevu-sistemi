using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Areas.Admin.Controllers;

public class VeterinerController : AdminTemelController
{
    private readonly VeterinerService _veterinerService;
    private readonly HizmetService _hizmetService;

    public VeterinerController(VeterinerService veterinerService, HizmetService hizmetService)
    {
        _veterinerService = veterinerService;
        _hizmetService = hizmetService;
    }

    public async Task<IActionResult> Index() => View(await _veterinerService.ListeleAsync());

    // Detay sayfası: hekimin bilgileri + çalışma saatleri (müsaitlik) yönetimi.
    public async Task<IActionResult> Detay(int id)
    {
        var veteriner = await _veterinerService.DetayGetirAsync(id);
        if (veteriner == null) return NotFound();
        return View(veteriner);
    }

    // ---------------- EKLE ----------------
    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        var model = new VeterinerFormViewModel { TumHizmetler = await _hizmetService.ListeleAsync() };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var veteriner = new Veteriner { AdSoyad = model.AdSoyad, Uzmanlik = model.Uzmanlik, Telefon = model.Telefon };
            var sonuc = await _veterinerService.EkleAsync(veteriner, model.SeciliHizmetIdleri, model.Email, model.Sifre);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = $"{veteriner.AdSoyad} eklendi. Şimdi çalışma saatlerini tanımlayın.";
                return RedirectToAction(nameof(Detay), new { id = veteriner.Id });   // SaveChanges sonrası Id dolmuş olur.
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        // Hata varsa: onay kutularının listesi formdan geri gelmediği için tekrar dolduruyoruz.
        model.TumHizmetler = await _hizmetService.ListeleAsync();
        return View(model);
    }

    // ---------------- DÜZENLE ----------------
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var v = await _veterinerService.DetayGetirAsync(id);
        if (v == null) return NotFound();

        // Entity -> ViewModel (formu doldurmak için)
        var model = new VeterinerFormViewModel
        {
            Id = v.Id,
            AdSoyad = v.AdSoyad,
            Uzmanlik = v.Uzmanlik,
            Telefon = v.Telefon,
            SeciliHizmetIdleri = v.Hizmetler.Select(h => h.Id).ToList(),
            MevcutHesapEmail = v.Kullanici?.Email,
            TumHizmetler = await _hizmetService.ListeleAsync()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (ModelState.IsValid)
        {
            var guncel = new Veteriner { Id = model.Id, AdSoyad = model.AdSoyad, Uzmanlik = model.Uzmanlik, Telefon = model.Telefon };
            var sonuc = await _veterinerService.GuncelleAsync(guncel, model.SeciliHizmetIdleri, model.Email, model.Sifre);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = $"{model.AdSoyad} güncellendi.";
                return RedirectToAction(nameof(Detay), new { id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }
        model.TumHizmetler = await _hizmetService.ListeleAsync();
        model.MevcutHesapEmail = (await _veterinerService.DetayGetirAsync(id))?.Kullanici?.Email;
        return View(model);
    }

    // ---------------- SİL ----------------
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var v = await _veterinerService.DetayGetirAsync(id);
        if (v == null) return NotFound();
        return View(v);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sonuc = await _veterinerService.SilAsync(id);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            var v = await _veterinerService.DetayGetirAsync(id);
            if (v == null) return NotFound();
            return View("Sil", v);
        }
        TempData["Mesaj"] = "Hekim silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- MÜSAİTLİK ----------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(MusaitlikEkleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Hata"] = "Başlangıç ve bitiş saatlerini girin.";
        }
        else
        {
            var sonuc = await _veterinerService.MusaitlikEkleAsync(
                model.VeterinerId, model.Gun, model.BaslangicSaati!.Value, model.BitisSaati!.Value);
            if (sonuc.Basarili) TempData["Mesaj"] = "Çalışma saati eklendi.";
            else TempData["Hata"] = sonuc.Hata;
        }
        return RedirectToAction(nameof(Detay), new { id = model.VeterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var veterinerId = await _veterinerService.MusaitlikSilAsync(id);
        if (veterinerId == null) return NotFound();
        TempData["Mesaj"] = "Çalışma saati silindi.";
        return RedirectToAction(nameof(Detay), new { id = veterinerId });
    }
}
