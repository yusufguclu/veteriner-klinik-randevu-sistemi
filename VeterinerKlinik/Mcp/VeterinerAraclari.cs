using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Mcp;

// =====================================================================
// MCP ARAÇLARI (Gün 9)
//
// MCP (Model Context Protocol): Bir yapay zekâ asistanının (Claude Desktop, VS Code...) BİZİM
// uygulamamızdaki işlevleri "araç" (tool) olarak çağırabilmesini sağlayan standart protokol.
// Asistan önce "hangi araçların var?" diye sorar (tools/list); biz her aracın adını, açıklamasını
// ve parametrelerini döneriz. Sonra kullanıcı "Pamuk'un sonraki aşısı ne zaman?" deyince asistan
// uygun aracı seçip çağırır (tools/call) ve cevabı kullanıcıya kendi cümleleriyle anlatır.
//
// [McpServerToolType]: bu sınıf araç içerir.  [McpServerTool(Name = ...)]: bu metod bir araçtır.
// [Description]: asistanın aracı ve parametreyi ANLAMASI için açıklama (asistan bunu okur!).
//
// ÖNEMLİ KURALLAR (ödev şartı):
//  1) İş kuralı burada YAZILMAZ. MVC sayfaları ve REST API'nin kullandığı AYNI servis metodları
//     çağrılır (RandevuService.OlusturAsync, AsiKaydiService.AsiTakvimiAsync...).
//     Çakışma kuralı değişirse üç yer birden (site, API, MCP) değişmiş olur.
//  2) Kullanıcı Id'si ASLA parametre olarak alınmaz. Token'ın içindeki imzalı "sub" claim'inden
//     okunur (KullaniciId). Parametre olsaydı asistan (ya da kötü niyetli biri) başkasının Id'sini yazardı.
//  3) /mcp ucu Program.cs'te "Bearer token + Uye rolü" ile korunuyor; token'sız istek buraya hiç gelmez (401).
//
// Sınıf her istekte DI ile yeniden oluşturulur: constructor'daki servisler ve DbContext o isteğe özeldir.
// =====================================================================
[McpServerToolType]
public class VeterinerAraclari
{
    private readonly IHttpContextAccessor _http;
    private readonly HizmetService _hizmetService;
    private readonly RandevuService _randevuService;
    private readonly EvcilHayvanService _hayvanService;
    private readonly AsiKaydiService _asiService;

    public VeterinerAraclari(IHttpContextAccessor http, HizmetService hizmetService, RandevuService randevuService,
                             EvcilHayvanService hayvanService, AsiKaydiService asiService)
    {
        _http = http;
        _hizmetService = hizmetService;
        _randevuService = randevuService;
        _hayvanService = hayvanService;
        _asiService = asiService;
    }

    // Token doğrulanınca ASP.NET Core kullanıcıyı HttpContext.User'a koyar ("sub" -> NameIdentifier).
    // IHttpContextAccessor: controller dışındaki bir sınıftan o anki isteğe ulaşmanın yolu.
    private string KullaniciId =>
        _http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new McpException("Kimlik doğrulanamadı. Geçerli bir erişim anahtarı (Bearer token) gönderin.");

    // Cevapları JSON metni olarak döndürüyoruz (Türkçe karakterler kaçışsız, okunaklı girintili).
    private static readonly JsonSerializerOptions JsonAyari = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.All)
    };
    private static string Json(object veri) => JsonSerializer.Serialize(veri, JsonAyari);

    // ---------------------------------------------------------------
    // 1) hizmetler  (okur) — asistan hizmet Id'lerini buradan öğrenir.
    // ---------------------------------------------------------------
    [McpServerTool(Name = "hizmetler", ReadOnly = true)]
    [Description("Kliniğin sunduğu hizmetleri (Id, ad, süre dakika, ücret TL) listeler. Diğer araçlardaki hizmetId değerini buradan öğren.")]
    public async Task<string> Hizmetler()
    {
        var hizmetler = await _hizmetService.ListeleAsync();
        return Json(hizmetler.Select(h => h.ToDto()));
    }

    // ---------------------------------------------------------------
    // 2) uygun_saatler  (okur) — ödevdeki örnek: uygun_saatler(hizmetId, tarih)
    // REST API'deki GET /api/hekimler/uygun ile AYNI servis metodu: UygunHekimlerAsync.
    // ---------------------------------------------------------------
    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Verilen gün, seçilen hizmet için boş olan hekimleri ve her hekimin boş başlangıç saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet Id'si (hizmetler aracından).")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örn: 2026-12-21")] string tarih)
    {
        var gun = TarihCoz(tarih);
        if (gun < DateOnly.FromDateTime(DateTime.Today))
            throw new McpException("Geçmiş bir tarih için uygun saat aranamaz.");
        if (await _hizmetService.GetirAsync(hizmetId) == null)
            throw new McpException($"{hizmetId} numaralı bir hizmet yok. Önce 'hizmetler' aracıyla listeyi al.");

        var sonuc = await _randevuService.UygunHekimlerAsync(hizmetId, gun);
        if (sonuc.Count == 0)
            return $"{gun:dd.MM.yyyy} günü bu hizmet için boş saati olan hekim yok. Başka bir gün deneyin.";

        return Json(sonuc.Select(x => new UygunHekimDto(x.Hekim.Id, x.Hekim.AdSoyad, x.Hekim.Uzmanlik,
                                                       x.Saatler.Select(s => s.ToString("HH:mm")).ToList())));
    }

    // ---------------------------------------------------------------
    // 3) hayvanlarim  (okur) — sadece token sahibinin hayvanları.
    // ---------------------------------------------------------------
    [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
    [Description("Giriş yapmış kullanıcının kayıtlı evcil hayvanlarını (ad, tür, ırk, yaş, kilo) listeler.")]
    public async Task<string> Hayvanlarim()
    {
        var hayvanlar = await _hayvanService.ListeleAsync(KullaniciId);
        if (hayvanlar.Count == 0) return "Kayıtlı evcil hayvanınız yok.";
        return Json(hayvanlar.Select(h => h.ToDto()));
    }

    // ---------------------------------------------------------------
    // 4) asi_takvimi  (okur) — ödevdeki örnek: asi_takvimi(hayvanAdi)
    // REST API'deki GET /api/hayvanlar/{id}/asilar ile AYNI servis metodu: AsiTakvimiAsync.
    // ---------------------------------------------------------------
    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Kullanıcının evcil hayvanının aşı geçmişini, yaklaşan ve geciken aşı dozlarını döner. KalanGun negatifse doz gecikmiştir.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı. Örn: Pamuk")] string hayvanAdi)
    {
        var hayvan = await TekHayvanBulAsync(hayvanAdi);
        var takvim = await _asiService.AsiTakvimiAsync(hayvan.Id, KullaniciId);
        return Json(takvim!);
    }

    // ---------------------------------------------------------------
    // 5) randevularim  (okur)
    // ---------------------------------------------------------------
    [McpServerTool(Name = "randevularim", ReadOnly = true)]
    [Description("Kullanıcının evcil hayvanlarına ait randevuları (yeniden eskiye) durumlarıyla birlikte listeler.")]
    public async Task<string> Randevularim()
    {
        var randevular = await _randevuService.UyeRandevulariAsync(KullaniciId);
        if (randevular.Count == 0) return "Hiç randevunuz yok.";
        return Json(randevular.Select(r => r.ToDto()));
    }

    // ---------------------------------------------------------------
    // 6) randevu_olustur  (VERİ YAZAR) — ödevdeki örnek: "Bekliyor" durumunda randevu oluşturur,
    // çakışma varsa nedenini açıklar.
    // Sitedeki "Randevu Al" sayfası ve POST /api/randevular ile AYNI metod: OlusturAsync.
    // 6 kuralın hepsi (sahiplik, hekim bu hizmeti veriyor mu, gelecek zaman, çalışma saati,
    // hekim çakışması, hayvan çakışması) orada; burada tekrar YAZILMADI.
    // ---------------------------------------------------------------
    [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false)]
    [Description("Kullanıcının evcil hayvanı için 'Onay bekliyor' durumunda randevu oluşturur. Saat dolu, hekim o hizmeti vermiyor ya da çalışma saati dışındaysa nedenini açıklayan hata döner. Önce uygun_saatler ile boş saat bulman önerilir.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı. Örn: Pamuk")] string hayvanAdi,
        [Description("Hizmet Id'si (hizmetler aracından).")] int hizmetId,
        [Description("Hekim Id'si (uygun_saatler aracından).")] int hekimId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örn: 2026-12-21")] string tarih,
        [Description("Başlangıç saati, HH:mm biçiminde. Örn: 10:30")] string saat)
    {
        var hayvan = await TekHayvanBulAsync(hayvanAdi);
        var gun = TarihCoz(tarih);
        if (!TimeOnly.TryParseExact(saat.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangicSaati))
            throw new McpException("Saat HH:mm biçiminde olmalı. Örn: 10:30");

        var (sonuc, randevuId) = await _randevuService.OlusturAsync(
            hayvan.Id, hekimId, hizmetId, gun.ToDateTime(baslangicSaati), KullaniciId);

        // İş kuralı ihlali (çakışma vb.): servisin Türkçe açıklaması asistana HATA olarak iletilir.
        if (!sonuc.Basarili) throw new McpException("Randevu oluşturulamadı: " + sonuc.Hata);

        var randevu = await _randevuService.UyeDetayAsync(randevuId, KullaniciId);
        return "Randevu oluşturuldu; hekim onayı bekleniyor.\n" + Json(randevu!.ToDto());
    }

    // --------------------------- yardımcılar ---------------------------

    private static DateOnly TarihCoz(string tarih) =>
        DateOnly.TryParseExact(tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun)
            ? gun
            : throw new McpException("Tarih yyyy-MM-dd biçiminde olmalı. Örn: 2026-12-21");

    // Ada göre tek bir hayvan bulur; bulunamazsa ya da aynı adda birden fazla varsa açıklayıcı hata verir.
    // Arama yalnızca token sahibinin hayvanları içinde yapılır (servis metodu SahipId ile süzer).
    private async Task<Models.EvcilHayvan> TekHayvanBulAsync(string hayvanAdi)
    {
        var eslesenler = await _hayvanService.AdaGoreBulAsync(hayvanAdi, KullaniciId);
        if (eslesenler.Count == 1) return eslesenler[0];

        var tumu = await _hayvanService.ListeleAsync(KullaniciId);
        var adlar = tumu.Count == 0 ? "(kayıtlı hayvan yok)" : string.Join(", ", tumu.Select(h => h.Ad));
        if (eslesenler.Count == 0)
            throw new McpException($"'{hayvanAdi}' adında bir evcil hayvanınız bulunamadı. Kayıtlı hayvanlarınız: {adlar}");
        throw new McpException($"'{hayvanAdi}' adında birden fazla hayvanınız var. Lütfen sitede adlarını ayırt edici şekilde düzenleyin.");
    }
}
