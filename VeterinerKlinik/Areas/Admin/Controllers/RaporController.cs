using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// /Admin/Rapor -> "Hizmet türüne göre randevu sayısı ve ciro" sayfası.
// Sayfa iskelet olarak gelir; tablo jQuery AJAX ile /api/raporlar/hizmet-ciro'dan doldurulur.
// API ucu da [Authorize(Roles = Admin)] ile korunuyor: sayfayı atlayıp API'yi çağıran üye 403 alır.
public class RaporController : AdminTemelController
{
    public IActionResult Index() => View();
}
