using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinik.Areas.Hekim.Controllers;

// /Hekim adresi area rotasında varsayılan olarak Panel/Index'e gider; hekimin ana sayfası randevu listesi.
public class PanelController : HekimTemelController
{
    public IActionResult Index() => RedirectToAction("Index", "Randevu");
}
