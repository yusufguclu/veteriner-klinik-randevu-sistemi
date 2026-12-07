using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Üyenin kendi evcil hayvanları: /EvcilHayvan, /EvcilHayvan/Detay/5, /EvcilHayvan/Ekle ...
// Her action servisi KullaniciId ile çağırır; sahiplik kontrolü serviste yapılır.
public class EvcilHayvanController : UyeTemelController
{
    private readonly EvcilHayvanService _hayvanService;

    public EvcilHayvanController(EvcilHayvanService hayvanService) => _hayvanService = hayvanService;

    // READ (liste)
    public async Task<IActionResult> Index() =>
        View(await _hayvanService.ListeleAsync(KullaniciId));

    // READ (detay + aşı kayıtları)
    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await _hayvanService.GetirAsync(id, KullaniciId);
        // Başkasının hayvanı da, hiç olmayan bir id de AYNI cevabı alır: 404.
        // NEDEN 403 (yasak) demiyoruz? 403 deseydik saldırgan "demek ki 7 numaralı hayvan VAR"
        // bilgisini öğrenirdi. 404 ile hiçbir şey öğrenemez.
        if (hayvan == null) return NotFound();
        return View(hayvan);
    }

    // CREATE
    [HttpGet]
    public IActionResult Ekle() => View(new EvcilHayvanFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(EvcilHayvanFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var hayvan = EntityyeCevir(model);
        var sonuc = await _hayvanService.EkleAsync(hayvan, model.Fotograf, KullaniciId);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View(model);
        }

        TempData["Mesaj"] = $"{hayvan.Ad} kaydedildi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });   // SaveChanges sonrası Id dolu gelir
    }

    // UPDATE
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await _hayvanService.GetirAsync(id, KullaniciId);
        if (hayvan == null) return NotFound();

        // Entity -> ViewModel (formu mevcut değerlerle doldurmak için)
        return View(new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotografYolu = hayvan.FotografYolu
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormViewModel model)
    {
        if (id != model.Id) return BadRequest();   // 400

        if (!ModelState.IsValid) return View(await FotografYoluylaAsync(model));

        var sonuc = await _hayvanService.GuncelleAsync(EntityyeCevir(model), model.Fotograf, model.FotografiKaldir, KullaniciId);
        if (!sonuc.Basarili)
        {
            if (sonuc.KayitYok) return NotFound();
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View(await FotografYoluylaAsync(model));
        }

        TempData["Mesaj"] = $"{model.Ad} güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    // DELETE (önce onay sayfası, sonra POST)
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await _hayvanService.GetirAsync(id, KullaniciId);
        if (hayvan == null) return NotFound();
        return View(hayvan);
    }

    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sonuc = await _hayvanService.SilAsync(id, KullaniciId);
        if (!sonuc.Basarili)
        {
            var hayvan = await _hayvanService.GetirAsync(id, KullaniciId);
            if (hayvan == null) return NotFound();   // başkasının hayvanı / yok
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            return View("Sil", hayvan);
        }
        TempData["Mesaj"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ViewModel -> Entity. [Required] kontrolü geçtiği için .Value güvenle kullanılabilir.
    // Dikkat: SahipId burada ATANMIYOR, onu servis giriş yapan kullanıcıdan atar.
    private static EvcilHayvan EntityyeCevir(EvcilHayvanFormViewModel model) => new()
    {
        Id = model.Id,
        Ad = model.Ad.Trim(),
        Tur = model.Tur,
        Irk = string.IsNullOrWhiteSpace(model.Irk) ? null : model.Irk.Trim(),
        DogumTarihi = model.DogumTarihi!.Value,
        Kilo = model.Kilo!.Value
    };

    // Form hatayla geri gösterilirken mevcut fotoğraf kaybolmasın diye yolunu tekrar dolduruyoruz.
    // (MevcutFotografYolu'nu formdan okumuyoruz; kullanıcı onu değiştirebilirdi.)
    private async Task<EvcilHayvanFormViewModel> FotografYoluylaAsync(EvcilHayvanFormViewModel model)
    {
        var hayvan = await _hayvanService.GetirAsync(model.Id, KullaniciId);
        model.MevcutFotografYolu = hayvan?.FotografYolu;
        return model;
    }
}
