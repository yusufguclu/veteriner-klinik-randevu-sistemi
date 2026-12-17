using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// /api/raporlar  -> sadece Admin (ciro bilgisi gizli). Üye/hekim çağırırsa 403.
[Route("api/raporlar")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarApiController : ApiTemelController
{
    private readonly RandevuService _randevuService;

    public RaporlarApiController(RandevuService randevuService) => _randevuService = randevuService;

    // GET /api/raporlar/hizmet-ciro?Baslangic=2026-12-01&Bitis=2026-12-31&VeterinerId=1
    // Hizmet türüne göre randevu sayısı ve ciro (GroupBy + Count + Sum, serviste).
    [HttpGet("hizmet-ciro")]
    public async Task<ActionResult<List<HizmetCiroDto>>> HizmetCiro([FromQuery] RandevuFiltresi filtre)
    {
        if (filtre.Baslangic.HasValue && filtre.Bitis.HasValue && filtre.Bitis < filtre.Baslangic)
            return BadRequest(new HataDto("Bitiş tarihi başlangıç tarihinden önce olamaz."));

        // Durum filtresi bu raporda anlamsız (rapor zaten durumlara göre sayıyor); yok sayıyoruz.
        filtre.Durum = null;
        return Ok(await _randevuService.HizmetCiroRaporuAsync(filtre));
    }
}
