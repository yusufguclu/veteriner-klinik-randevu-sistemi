using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    // /Home/Hekimler -> "Hekimlerimiz" sayfası. Sayfa BOŞ bir iskelet olarak gelir;
    // veriler tarayıcıda jQuery AJAX ile REST API'den (/api/hekimler, /api/hizmetler) çekilir.
    // Bu yüzden action'da hiçbir servis çağrısı yok (Gün 8).
    public IActionResult Hekimler()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
