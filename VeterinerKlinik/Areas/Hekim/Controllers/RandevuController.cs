using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Areas.Hekim.Controllers;

// Hekimin randevuları: /Hekim/Randevu, /Hekim/Randevu/Detay/5
// Onay, red ve muayene notu POST ile. Hekim SADECE kendi randevularını görür ve yönetir.
public class RandevuController : HekimTemelController
{
    private readonly RandevuService _randevuService;

    // Bu controller hekim area'sında; dolayısıyla burada adminMi her zaman false.
    private const bool AdminMi = false;

    public RandevuController(RandevuService randevuService) => _randevuService = randevuService;

    // [FromQuery]: filtre nesnesinin alanları adres çubuğundan (?Durum=Bekliyor&Baslangic=...) doldurulur.
    public async Task<IActionResult> Index([FromQuery] RandevuFiltresi filtre)
    {
        ViewBag.Hekim = await _randevuService.HekimKaydiAsync(KullaniciId);   // null ise hesap hekime bağlı değil
        ViewBag.Filtre = filtre;
        return View(await _randevuService.YonetimListesiAsync(filtre, KullaniciId, AdminMi));
    }

    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await _randevuService.YonetimDetayAsync(id, KullaniciId, AdminMi);
        if (randevu == null) return NotFound();   // başka hekimin randevusu da 404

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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Muayene(int id, string? muayeneNotu) =>
        SonucaGoreYonlendir(await _randevuService.MuayeneNotuKaydetAsync(id, muayeneNotu, KullaniciId, AdminMi),
            id, "Muayene notu kaydedildi, randevu tamamlandı.");

    // Ortak: KayitYok -> 404, hata -> kırmızı mesaj, başarı -> yeşil mesaj; hepsinde detay sayfasına dön (PRG).
    private IActionResult SonucaGoreYonlendir(IslemSonucu sonuc, int id, string basariMesaji)
    {
        if (sonuc.KayitYok) return NotFound();
        if (sonuc.Basarili) TempData["Mesaj"] = basariMesaji;
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Detay), new { id });
    }
}
