using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// /api/randevular  -> giriş yapmış herkes; ama herkes FARKLI veri görür:
//   Üye      -> sadece kendi hayvanlarının randevuları
//   Veteriner-> sadece kendisine gelen randevular
//   Admin    -> tüm randevular
// Bu ayrım yine serviste (UyeRandevulariAsync / YetkiliRandevular). Controller sadece rolü söyler.
[Route("api/randevular")]
[Authorize]
public class RandevularApiController : ApiTemelController
{
    private readonly RandevuService _randevuService;

    public RandevularApiController(RandevuService randevuService) => _randevuService = randevuService;

    // GET /api/randevular?Durum=Bekliyor&Baslangic=2026-12-01&Bitis=2026-12-31&VeterinerId=1
    // Filtreler isteğe bağlı; MVC listelerindeki RandevuFiltresi sınıfının aynısı.
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele([FromQuery] RandevuFiltresi filtre)
    {
        List<Randevu> randevular;
        if (User.IsInRole(Roller.Uye))
            randevular = await _randevuService.UyeRandevulariAsync(KullaniciId, filtre);
        else
            // adminMi: rol, imzalı çerezden gelir; istemci değiştiremez.
            randevular = await _randevuService.YonetimListesiAsync(filtre, KullaniciId, adminMi: User.IsInRole(Roller.Admin));

        return Ok(randevular.Select(r => r.ToDto()).ToList());
    }

    // GET /api/randevular/5  -> 200 ya da 404 (yoksa da, başkasınınsa da 404)
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = User.IsInRole(Roller.Uye)
            ? await _randevuService.UyeDetayAsync(id, KullaniciId)
            : await _randevuService.YonetimDetayAsync(id, KullaniciId, adminMi: User.IsInRole(Roller.Admin));
        if (randevu == null) return NotFound(new HataDto("Randevu bulunamadı."));
        return Ok(randevu.ToDto());
    }

    // POST /api/randevular   gövde (JSON):
    //   { "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 1, "baslangicZamani": "2026-12-21T10:00:00" }
    // Cevaplar:
    //   201 Created  + Location başlığı (/api/randevular/{yeniId}) + oluşan randevu
    //   400          -> eksik alan, çakışma, çalışma saati dışı, geçmiş zaman...
    //   404          -> hayvan yok ya da başkasının
    //
    // [ValidateAntiForgeryToken] NEDEN? Bu uç ÇEREZLE kimlik doğruluyor. Çerez, tarayıcı tarafından
    // her isteğe otomatik eklenir; kötü niyetli başka bir site kullanıcının tarayıcısına bu isteği
    // attırabilir (CSRF, Gün 3). Token, isteğin bizim sayfamızdan geldiğini kanıtlar.
    // AJAX'ta token "RequestVerificationToken" başlığıyla gönderilir.
    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto istek)
    {
        // Buraya geldiysek [Required] kuralları geçti ([ApiController] aksi halde 400 dönerdi).
        var (sonuc, randevuId) = await _randevuService.OlusturAsync(
            istek.EvcilHayvanId!.Value, istek.VeterinerId!.Value, istek.HizmetId!.Value,
            istek.BaslangicZamani!.Value, KullaniciId);
        if (!sonuc.Basarili) return HataCevabi(sonuc);

        var randevu = await _randevuService.UyeDetayAsync(randevuId, KullaniciId);
        // CreatedAtAction: 201 döner ve "Location" başlığına yeni kaydın adresini yazar
        // (Getir action'ının adresi: /api/randevular/{id}).
        return CreatedAtAction(nameof(Getir), new { id = randevuId }, randevu!.ToDto());
    }

    // POST /api/randevular/5/iptal  -> 200 (güncel randevu) / 400 (durum uygun değil) / 404
    [HttpPost("{id:int}/iptal")]
    [Authorize(Roles = Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<RandevuDto>> Iptal(int id)
    {
        var sonuc = await _randevuService.IptalEtAsync(id, KullaniciId);
        if (!sonuc.Basarili) return HataCevabi(sonuc);

        var randevu = await _randevuService.UyeDetayAsync(id, KullaniciId);
        return Ok(randevu!.ToDto());
    }
}
