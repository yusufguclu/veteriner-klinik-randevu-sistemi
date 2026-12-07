using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Aşı kayıtları. Ayrı bir liste sayfası yok: aşılar hayvanın Detay sayfasında listeleniyor.
//   /AsiKaydi/Ekle?hayvanId=1   /AsiKaydi/Duzenle/5   /AsiKaydi/Sil/5
public class AsiKaydiController : UyeTemelController
{
    private readonly AsiKaydiService _asiService;
    private readonly EvcilHayvanService _hayvanService;

    public AsiKaydiController(AsiKaydiService asiService, EvcilHayvanService hayvanService)
    {
        _asiService = asiService;
        _hayvanService = hayvanService;
    }

    // CREATE
    [HttpGet]
    public async Task<IActionResult> Ekle(int hayvanId)
    {
        // Formu göstermeden önce bile sahiplik kontrolü: başkasının hayvanına form açılmaz.
        var hayvan = await _hayvanService.GetirAsync(hayvanId, KullaniciId);
        if (hayvan == null) return NotFound();

        return View(new AsiKaydiFormViewModel
        {
            EvcilHayvanId = hayvan.Id,
            HayvanAdi = hayvan.Ad,
            YapildigiTarih = DateOnly.FromDateTime(DateTime.Today)   // kolaylık: bugünü öner
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiKaydiFormViewModel model)
    {
        if (!ModelState.IsValid) return View(await HayvanAdiylaAsync(model));

        var sonuc = await _asiService.EkleAsync(EntityyeCevir(model), KullaniciId);
        if (!sonuc.Basarili)
        {
            if (sonuc.KayitYok) return NotFound();   // hidden alan değiştirilmiş
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View(await HayvanAdiylaAsync(model));
        }

        TempData["Mesaj"] = $"\"{model.AsiAdi}\" aşı kaydı eklendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = model.EvcilHayvanId });
    }

    // UPDATE
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var asi = await _asiService.GetirAsync(id, KullaniciId);
        if (asi == null) return NotFound();

        return View(new AsiKaydiFormViewModel
        {
            Id = asi.Id,
            EvcilHayvanId = asi.EvcilHayvanId,
            HayvanAdi = asi.EvcilHayvan.Ad,
            AsiAdi = asi.AsiAdi,
            YapildigiTarih = asi.YapildigiTarih,
            SonrakiDozTarihi = asi.SonrakiDozTarihi
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiKaydiFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        // Hayvan adını ve hayvan id'sini formdan değil, VERİTABANINDAN alıyoruz.
        var mevcut = await _asiService.GetirAsync(id, KullaniciId);
        if (mevcut == null) return NotFound();
        model.EvcilHayvanId = mevcut.EvcilHayvanId;
        model.HayvanAdi = mevcut.EvcilHayvan.Ad;

        if (!ModelState.IsValid) return View(model);

        var sonuc = await _asiService.GuncelleAsync(EntityyeCevir(model), KullaniciId);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View(model);
        }

        TempData["Mesaj"] = $"\"{model.AsiAdi}\" aşı kaydı güncellendi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = mevcut.EvcilHayvanId });
    }

    // DELETE
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var asi = await _asiService.GetirAsync(id, KullaniciId);
        if (asi == null) return NotFound();
        return View(asi);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var (sonuc, hayvanId) = await _asiService.SilAsync(id, KullaniciId);
        if (!sonuc.Basarili) return NotFound();

        TempData["Mesaj"] = "Aşı kaydı silindi.";
        return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvanId });
    }

    private static AsiKaydi EntityyeCevir(AsiKaydiFormViewModel model) => new()
    {
        Id = model.Id,
        EvcilHayvanId = model.EvcilHayvanId,
        AsiAdi = model.AsiAdi.Trim(),
        YapildigiTarih = model.YapildigiTarih!.Value,
        SonrakiDozTarihi = model.SonrakiDozTarihi
    };

    // Hatalı form tekrar gösterilirken başlıktaki hayvan adını veritabanından doldur.
    private async Task<AsiKaydiFormViewModel> HayvanAdiylaAsync(AsiKaydiFormViewModel model)
    {
        var hayvan = await _hayvanService.GetirAsync(model.EvcilHayvanId, KullaniciId);
        model.HayvanAdi = hayvan?.Ad;
        return model;
    }
}
