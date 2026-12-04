using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Areas.Admin.Controllers;

// Tüm admin controller'larının ortak atası.
//  [Area("Admin")]               -> bu controller'lar /Admin/... adresinde çalışır, view'lar Areas/Admin/Views altında aranır.
//  [Authorize(Roles = "Admin")]  -> giriş yapmamış kişi giriş sayfasına, Admin olmayan kişi "Erişim Engellendi"ye gider.
// Bu iki etiketi her controller'a ayrı ayrı yazmak yerine buraya bir kez yazdık;
// kalıtım (inheritance) sayesinde alt sınıflara geçer. Birini eklemeyi UNUTMA riski kalmaz.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public abstract class AdminTemelController : Controller
{
}
