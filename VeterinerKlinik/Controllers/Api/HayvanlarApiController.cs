using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// /api/hayvanlar  -> sadece Üye; her uç SADECE giriş yapan üyenin hayvanlarını döner.
// Sahiplik kontrolü MVC sayfalarıyla AYNI servis metodlarında (SahipId == kullaniciId).
[Route("api/hayvanlar")]
[Authorize(Roles = Roller.Uye)]
public class HayvanlarApiController : ApiTemelController
{
    private readonly EvcilHayvanService _hayvanService;
    private readonly AsiKaydiService _asiService;

    public HayvanlarApiController(EvcilHayvanService hayvanService, AsiKaydiService asiService)
    {
        _hayvanService = hayvanService;
        _asiService = asiService;
    }

    // GET /api/hayvanlar  -> kendi hayvanlarım
    [HttpGet]
    public async Task<ActionResult<List<EvcilHayvanDto>>> Listele()
    {
        var hayvanlar = await _hayvanService.ListeleAsync(KullaniciId);
        return Ok(hayvanlar.Select(h => h.ToDto()).ToList());
    }

    // GET /api/hayvanlar/1/asilar  -> aşı geçmişi + yaklaşan + geciken dozlar
    // Başkasının hayvanının id'si yazılırsa 404 (IDOR koruması; Gün 5'teki "neden 403 değil 404" mantığı).
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var takvim = await _asiService.AsiTakvimiAsync(id, KullaniciId);
        if (takvim == null) return NotFound(new HataDto("Evcil hayvan bulunamadı."));
        return Ok(takvim);
    }
}
