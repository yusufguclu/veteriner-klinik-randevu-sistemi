using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers.Api;

// =====================================================================
// REST API controller'larının ortak atası.
//
// MVC controller ile farkı:
//   - "Controller" değil "ControllerBase"den türer: View() yok, çünkü HTML değil JSON döneriz.
//   - [ApiController]: (1) model geçersizse action'a girmeden otomatik 400 döner,
//                      (2) karmaşık parametreleri istek gövdesindeki JSON'dan okur ([FromBody]),
//                      (3) sadece attribute routing ([Route("api/...")]) ile çalışır.
//   - Adresler isimdir, fiil değildir: /api/randevular  (GET = listele, POST = oluştur)
//     MVC'deki /Randevu/Al gibi fiilli adresler yerine HTTP metodu "ne yapılacağını" söyler.
//
// Kimlik: Bugün API, sitenin giriş ÇEREZİYLE çalışıyor (jQuery AJAX aynı tarayıcıdan çağırıyor).
// Giriş yapılmamışsa 401, rolü yetmiyorsa 403 döner (Program.cs'te yönlendirme yerine kod ayarı).
// =====================================================================
[ApiController]
public abstract class ApiTemelController : ControllerBase
{
    // UyeTemelController'daki gibi: kullanıcı Id'si imzalı çerezdeki claim'den, istekten ASLA.
    protected string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Servisin iş kuralı cevabını doğru HTTP durum koduna çevirir:
    //   KayitYok (yok ya da başkasının) -> 404 Not Found
    //   diğer kural ihlalleri (çakışma, geçmiş tarih...) -> 400 Bad Request
    protected ActionResult HataCevabi(IslemSonucu sonuc) =>
        sonuc.KayitYok
            ? NotFound(new HataDto(sonuc.Hata!))
            : BadRequest(new HataDto(sonuc.Hata!));
}
