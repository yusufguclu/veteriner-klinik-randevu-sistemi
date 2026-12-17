using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// /api/hekimler  -> herkese açık: hekim listesi ve "o gün uygun hekimler".
// (Randevu ALMAK için giriş gerekir; ama kimin ne zaman boş olduğunu görmek herkese açık.)
[Route("api/hekimler")]
public class HekimlerApiController : ApiTemelController
{
    private readonly VeterinerService _veterinerService;
    private readonly RandevuService _randevuService;
    private readonly HizmetService _hizmetService;

    public HekimlerApiController(VeterinerService veterinerService, RandevuService randevuService, HizmetService hizmetService)
    {
        _veterinerService = veterinerService;
        _randevuService = randevuService;
        _hizmetService = hizmetService;
    }

    // GET /api/hekimler                         -> tüm hekimler
    // GET /api/hekimler?hizmetId=2              -> sadece 2 numaralı hizmeti verenler
    // GET /api/hekimler?uzmanlik=cerrahi        -> uzmanlığında "cerrahi" geçenler
    // [FromQuery]: değer adresin "?..." kısmından okunur. Filtreleme serviste LINQ ile yapılır.
    [HttpGet]
    public async Task<ActionResult<List<HekimDto>>> Listele([FromQuery] int? hizmetId, [FromQuery] string? uzmanlik)
    {
        var hekimler = await _veterinerService.AraAsync(hizmetId, uzmanlik);
        return Ok(hekimler.Select(v => v.ToDto()).ToList());
    }

    // GET /api/hekimler/1  -> 200 ya da 404
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HekimDto>> Getir(int id)
    {
        var hekim = await _veterinerService.DetayGetirAsync(id);
        if (hekim == null) return NotFound(new HataDto("Hekim bulunamadı."));
        return Ok(hekim.ToDto());
    }

    // GET /api/hekimler/uygun?hizmetId=1&tarih=2026-12-21
    // "Belirli bir tarihte, seçilen hizmet için uygun hekimler" + her hekimin boş saatleri.
    //   400 -> parametre eksik ya da tarih geçmişte
    //   404 -> böyle bir hizmet yok
    //   200 -> liste (o gün kimse boş değilse BOŞ liste; bu bir hata değil)
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunHekimDto>>> Uygun([FromQuery] int? hizmetId, [FromQuery] DateOnly? tarih)
    {
        if (!hizmetId.HasValue || !tarih.HasValue)
            return BadRequest(new HataDto("hizmetId ve tarih (yyyy-MM-dd) parametreleri zorunludur."));
        if (tarih.Value < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new HataDto("Geçmiş bir tarih için uygun hekim aranamaz."));
        if (await _hizmetService.GetirAsync(hizmetId.Value) == null)
            return NotFound(new HataDto("Hizmet bulunamadı."));

        var sonuc = await _randevuService.UygunHekimlerAsync(hizmetId.Value, tarih.Value);
        return Ok(sonuc
            .Select(x => new UygunHekimDto(x.Hekim.Id, x.Hekim.AdSoyad, x.Hekim.Uzmanlik,
                                           x.Saatler.Select(s => s.ToString("HH:mm")).ToList()))
            .ToList());
    }
}
