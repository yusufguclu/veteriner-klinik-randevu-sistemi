using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Services;
using VeterinerKlinik.ViewModels;

namespace VeterinerKlinik.Controllers;

// Üyenin randevuları: /Randevu (Randevularım), /Randevu/Al, /Randevu/Iptal/5 (POST)
// Onay / red / muayene notu (hekim ve admin tarafı) Gün 7'de.
public class RandevuController : UyeTemelController
{
    private readonly RandevuService _randevuService;
    private readonly EvcilHayvanService _hayvanService;
    private readonly HizmetService _hizmetService;

    public RandevuController(RandevuService randevuService, EvcilHayvanService hayvanService, HizmetService hizmetService)
    {
        _randevuService = randevuService;
        _hayvanService = hayvanService;
        _hizmetService = hizmetService;
    }

    // Randevularım
    public async Task<IActionResult> Index() =>
        View(await _randevuService.UyeRandevulariAsync(KullaniciId));

    // Randevu detayı (muayene notu dahil). Başkasının randevusu -> 404.
    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await _randevuService.UyeDetayAsync(id, KullaniciId);
        if (randevu == null) return NotFound();
        return View(randevu);
    }

    // 1. ADIM (GET): seçimler adres çubuğundan gelir: /Randevu/Al?HizmetId=1&VeterinerId=2&Tarih=2026-12-14
    // NEDEN GET? Bu adım hiçbir şey KAYDETMİYOR, sadece arıyor. Arama/filtreleme GET ile yapılır
    // (sayfa yenilenebilir, adres paylaşılabilir). Veriyi DEĞİŞTİREN 2. adım ise POST.
    [HttpGet]
    public async Task<IActionResult> Al(int? evcilHayvanId, int? hizmetId, int? veterinerId, DateOnly? tarih)
    {
        var model = new RandevuAlViewModel
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            Tarih = tarih ?? DateOnly.FromDateTime(DateTime.Today.AddDays(1))   // varsayılan: yarın
        };
        // GET'te doğrulama hatası göstermiyoruz (kullanıcı henüz bir şey göndermedi).
        // Ayrıca tag helper'lar değeri önce ModelState'ten okur; temizlemezsek controller'ın
        // düzelttiği değerler (ör. sıfırlanan hekim seçimi) ekrana yansımaz.
        ModelState.Clear();
        await SecenekleriDoldurAsync(model);
        return View(model);
    }

    // 2. ADIM (POST): randevuyu oluştur.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Al(RandevuAlViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        // DİKKAT: Sayfada gösterilen saat listesine GÜVENMİYORUZ. Kullanıcı listede olmayan bir saati
        // elle gönderebilir ya da biri o arada aynı saati almış olabilir. Servis HER kuralı yeniden kontrol eder.
        var baslangic = model.Tarih!.Value.ToDateTime(model.Saat!.Value);
        var (sonuc, _) = await _randevuService.OlusturAsync(
            model.EvcilHayvanId!.Value, model.VeterinerId!.Value, model.HizmetId!.Value, baslangic, KullaniciId);

        if (sonuc.KayitYok) return NotFound();   // başkasının hayvanı (IDOR denemesi)
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
            model.Saat = null;
            ModelState.Remove(nameof(model.Saat));   // seçilen saat ekranda işaretli kalmasın
            await SecenekleriDoldurAsync(model);   // güncel boş saatleri tekrar göster
            return View(model);
        }

        TempData["Mesaj"] = $"Randevu talebiniz alındı: {baslangic:dd.MM.yyyy HH:mm}. Hekim onayladığında durumu \"Onaylandı\" olacak.";
        return RedirectToAction(nameof(Index));
    }

    // İptal (POST). Ayrı bir onay sayfası yok; butonda JavaScript confirm() ile soruyoruz.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await _randevuService.IptalEtAsync(id, KullaniciId);
        if (sonuc.KayitYok) return NotFound();

        if (sonuc.Basarili) TempData["Mesaj"] = "Randevu iptal edildi.";
        else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Index));
    }

    // Açılır listeleri ve (seçimler tamamsa) uygun saatleri doldurur.
    private async Task SecenekleriDoldurAsync(RandevuAlViewModel model)
    {
        model.Hayvanlar = await _hayvanService.ListeleAsync(KullaniciId);   // sadece KENDİ hayvanları
        model.Hizmetler = await _hizmetService.ListeleAsync();

        if (model.HizmetId is int hizmetId)
        {
            model.SeciliHizmet = model.Hizmetler.FirstOrDefault(h => h.Id == hizmetId);
            model.Hekimler = await _randevuService.HizmetiVerenHekimlerAsync(hizmetId);
            // Hizmet değiştirildiyse önceki hekim bu hizmeti vermiyor olabilir -> seçimi temizle.
            if (model.VeterinerId.HasValue && model.Hekimler.All(v => v.Id != model.VeterinerId))
            {
                model.VeterinerId = null;
                ModelState.Remove(nameof(model.VeterinerId));
            }
        }
        else
        {
            model.VeterinerId = null;
            ModelState.Remove(nameof(model.VeterinerId));
        }

        if (model.SaatlerArandi)
            model.UygunSaatler = await _randevuService.UygunSaatlerAsync(
                model.VeterinerId!.Value, model.HizmetId!.Value, model.Tarih!.Value);
    }
}
