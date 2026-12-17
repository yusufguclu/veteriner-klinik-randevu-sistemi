using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// /api/hizmetler  -> herkese açık (giriş gerekmez): kliniğin hizmet listesi ve fiyatları.
[Route("api/hizmetler")]
public class HizmetlerApiController : ApiTemelController
{
    private readonly HizmetService _hizmetService;

    public HizmetlerApiController(HizmetService hizmetService) => _hizmetService = hizmetService;

    // GET /api/hizmetler  -> 200 + liste
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele()
    {
        var hizmetler = await _hizmetService.ListeleAsync();
        return Ok(hizmetler.Select(h => h.ToDto()).ToList());
    }

    // GET /api/hizmetler/3  -> 200 ya da 404
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HizmetDto>> Getir(int id)
    {
        var hizmet = await _hizmetService.GetirAsync(id);
        if (hizmet == null) return NotFound(new HataDto("Hizmet bulunamadı."));
        return Ok(hizmet.ToDto());
    }
}
