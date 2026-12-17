// =====================================================================
// Program.cs  ->  Uygulamanın giriş noktası.
// İki bölümden oluşur:
//   1) builder.Services... : Servis kaydı (Dependency Injection konteynerine
//      "bu sınıflara ihtiyaç olursa nasıl oluşturulacağını" söyleriz).
//   2) app.Use... / app.Map... : Middleware hattı (pipeline). Gelen her HTTP
//      isteği bu satırlardan YUKARIDAN AŞAĞIYA sırayla geçer. Sıra önemlidir!
// =====================================================================

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- 1) SERVİS KAYDI (DI) ----------
// MVC'nin Controller + View (Razor) altyapısını ekler. REST API controller'ları da aynı altyapıyı kullanır.
// AddJsonOptions: API'nin döndürdüğü JSON'un biçimi (Gün 8).
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        // Enum'lar sayı (0, 1) yerine adıyla yazılsın: "Durum": "Bekliyor". Okuyan için anlaşılır.
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        // Türkçe karakterler "ü" gibi kaçış dizisi yerine olduğu gibi yazılsın ("Muayene Ücreti").
        options.JsonSerializerOptions.Encoder =
            System.Text.Encodings.Web.JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.All);
    });

// Razor varsayılan olarak ASCII dışı karakterleri kodlar ("ö" -> "&#xF6;").
// Tarayıcı yine doğru gösterir ama sayfa kaynağı okunaksız olur. Türkçe karakterler
// olduğu gibi yazılsın diye tüm Unicode aralıklarına izin veriyoruz.
// (Güvenlik etkilenmez: <, >, ", & gibi tehlikeli karakterler yine kodlanır.)
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(options =>
    options.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));

// Veritabanı: UygulamaDbContext'i DI konteynerine kaydediyoruz.
// Bağlantı dizesi appsettings.json içindeki "ConnectionStrings:VarsayilanBaglanti"dan okunur.
// Artık bir controller constructor'ında UygulamaDbContext isterse, ASP.NET Core onu
// her HTTP isteği için bir kez oluşturup verir (Scoped yaşam süresi).
var baglantiDizesi = builder.Configuration.GetConnectionString("VarsayilanBaglanti")
    ?? throw new InvalidOperationException("Bağlantı dizesi 'VarsayilanBaglanti' bulunamadı.");
builder.Services.AddDbContext<UygulamaDbContext>(options => options.UseSqlServer(baglantiDizesi));

// Identity: kullanıcı / rol / şifre / oturum altyapısı.
//  - Kullanici: bizim kullanıcı sınıfımız, IdentityRole: hazır rol sınıfı.
//  - AddEntityFrameworkStores: kullanıcıları ve rolleri UygulamaDbContext üzerinden
//    veritabanında (AspNetUsers, AspNetRoles...) sakla.
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
    {
        // Ödev, admin şifresinin "sau" olmasını istiyor. Varsayılan kurallar
        // (en az 6 karakter, büyük harf, rakam, sembol) bunu reddeder. Bu yüzden
        // kuralları BİLEREK gevşetiyoruz. Gerçek bir sistemde bunu yapmazdık.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;

        // Aynı e-posta ile iki hesap açılamasın.
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<UygulamaDbContext>()
    .AddDefaultTokenProviders();

// Oturum çerezi (cookie) ayarları: giriş yapmamış biri [Authorize] olan bir sayfaya
// giderse LoginPath'e, rolü yetmiyorsa AccessDeniedPath'e yönlendirilir.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);

    // REST API (Gün 8): /api/... adreslerinde giriş sayfasına YÖNLENDİRME (302) yapmak yanlış olur;
    // JSON bekleyen istemci HTML bir giriş sayfası alırdı. API'de doğru cevap durum kodudur:
    //   401 Unauthorized = "kim olduğunu bilmiyorum, giriş yap"
    //   403 Forbidden    = "kim olduğunu biliyorum ama bu işe yetkin yok"
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// Servis katmanı (iş kuralları). AddScoped: her HTTP isteği için BİR örnek oluşturulur
// ve o istek boyunca paylaşılır (DbContext de Scoped olduğu için servisler de Scoped olmalı).
builder.Services.AddScoped<HizmetService>();
builder.Services.AddScoped<VeterinerService>();
builder.Services.AddScoped<KlinikService>();
builder.Services.AddScoped<EvcilHayvanService>();
builder.Services.AddScoped<AsiKaydiService>();
builder.Services.AddScoped<RandevuService>();

// ---------- MCP SUNUCUSU + TOKEN İLE KORUMA (Gün 9) ----------
// 1) İmza anahtarı: user-secrets'tan okunur (repoya GİRMEZ). Ayarlamak için (VeterinerKlinik klasöründe):
//      dotnet user-secrets set "Jwt:Anahtar" "<en az 32 karakterlik rastgele bir metin>"
//    Anahtar yoksa uygulama yine açılır ama her açılışta RASTGELE bir anahtar üretir:
//    o zaman eski token'lar yeniden başlatınca geçersiz olur (uyarı loglanır).
var jwtAnahtarMetni = builder.Configuration["Jwt:Anahtar"];
var jwtAnahtarGecici = string.IsNullOrWhiteSpace(jwtAnahtarMetni);
var jwtAnahtarBaytlari = jwtAnahtarGecici
    ? System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)
    : System.Text.Encoding.UTF8.GetBytes(jwtAnahtarMetni!);
if (jwtAnahtarBaytlari.Length < 32)
    throw new InvalidOperationException("Jwt:Anahtar en az 32 karakter olmalı (HMAC-SHA256 için 256 bit).");
var jwtAnahtari = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(jwtAnahtarBaytlari);
builder.Services.AddSingleton(new TokenService(jwtAnahtari));

// 2) Kimlik doğrulama: Identity'nin ÇEREZ şeması varsayılan olarak KALIR (site sayfaları çerezle çalışır).
//    Yanına "Bearer" adında İKİNCİ bir şema ekliyoruz: "Authorization: Bearer <token>" başlığını okur,
//    imzayı, yayıncıyı, hedefi ve süreyi kontrol eder. Bu şemayı sadece /mcp ucu kullanır.
builder.Services.AddAuthentication()
    .AddJwtBearer(Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = TokenService.Yayinci,
            ValidateAudience = true,
            ValidAudience = TokenService.Hedef,
            ValidateLifetime = true,                 // süresi dolan token reddedilir
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwtAnahtari,          // imza bu anahtarla kontrol edilir
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        // MapInboundClaims (varsayılan true): token'daki "sub" -> ClaimTypes.NameIdentifier, "role" -> ClaimTypes.Role.
        // Böylece MCP'de de sitedeki gibi User.FindFirstValue(ClaimTypes.NameIdentifier) ve rol kontrolü çalışır.
    });

// 3) Yetki politikası: "McpErisimi" = Bearer şemasıyla doğrulanmış + Uye rolünde olmalı.
//    AddAuthenticationSchemes("Bearer"): bu uçta ÇEREZ geçmez. Tarayıcıda giriş yapmış olmak
//    MCP için yetmez; token şart. Başarısızsa 401 (giriş sayfasına yönlendirme YOK).
builder.Services.AddAuthorization(options =>
    options.AddPolicy("McpErisimi", policy => policy
        .AddAuthenticationSchemes(Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser()
        .RequireRole(Roller.Uye)));

// 4) MCP sunucusu: HTTP üzerinden (Streamable HTTP; bu sürümde varsayılan "stateless":
//    her istek kendi içinde tamamdır, sunucu oturum tutmaz). Araçlar Mcp/VeterinerAraclari.cs'te.
//    IHttpContextAccessor: araç sınıfının o anki isteğin kullanıcısına (token'daki Id) ulaşabilmesi için.
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<VeterinerKlinik.Mcp.VeterinerAraclari>();

var app = builder.Build();

if (jwtAnahtarGecici)
    app.Logger.LogWarning("Jwt:Anahtar ayarlı değil; geçici rastgele anahtar kullanılıyor. " +
                          "MCP token'ları uygulama yeniden başlayınca geçersiz olur. Ayarlamak için: " +
                          "dotnet user-secrets set \"Jwt:Anahtar\" \"<en az 32 karakter>\"");

// Uygulama açılırken: bekleyen migration'ları uygula, rolleri ve başlangıç
// kullanıcılarını oluştur (yoksa). Ayrıntılar Data/VeriTohumlayici.cs içinde.
await VeriTohumlayici.TohumlaAsync(app.Services);

// ---------- 2) MIDDLEWARE HATTI ----------
if (!app.Environment.IsDevelopment())
{
    // Canlı ortamda hata olursa kullanıcıya ayrıntı yerine /Home/Error sayfası gösterilir.
    app.UseExceptionHandler("/Home/Error");
    // HSTS: tarayıcıya "bu siteye hep HTTPS ile gel" der.
    app.UseHsts();
}

// KÜLTÜR (dil/bölge) AYARI: Uygulama hangi bilgisayarda çalışırsa çalışsın Türkçe (tr-TR) olsun.
//  - Ekranda: 1.250,50 ₺ , 04.12.2026 , "Pazartesi" gibi Türkçe biçimler.
//  - Formdan gelen sayılar: "750,50" virgüllü ondalık olarak okunur.
// Bunu sabitlemeseydik, İngilizce bir sunucuda "750,50" -> 75050 gibi yanlış okunabilirdi.
var turkce = new System.Globalization.CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(turkce),
    SupportedCultures = [turkce],
    SupportedUICultures = [turkce]
});

app.UseHttpsRedirection();   // http:// isteklerini https:// adresine yönlendirir.
app.UseRouting();            // URL'ye bakıp hangi controller/action'a gideceğini belirler.

// SIRA ÖNEMLİ: Önce "kimsin?" (Authentication: çerezi okuyup kullanıcıyı tanır),
// sonra "yetkin var mı?" (Authorization: [Authorize] ve rolleri kontrol eder).
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();       // wwwroot içindeki css/js/resim dosyalarını sunar.

// MapStaticAssets sadece DERLEME anında wwwroot'ta olan dosyaları bilir (bir liste çıkarır).
// Kullanıcının çalışma sırasında yüklediği hayvan fotoğrafları (wwwroot/uploads/...) o listede
// yok; onları da sunabilmek için klasik statik dosya middleware'ini ekliyoruz.
app.UseStaticFiles();

// REST API controller'ları (Controllers/Api) rota şablonu değil, kendi üzerlerindeki
// [Route("api/...")] etiketleriyle eşleşir (attribute routing). MapControllers bunları açıkça bağlar.
app.MapControllers();

// MCP ucu: http://localhost:5184/mcp  — sadece "McpErisimi" politikasını geçen (geçerli token + Uye) istekler.
// MCP istemcisi (Inspector, Claude Desktop...) tüm araç çağrılarını bu tek adrese POST eder (JSON-RPC).
app.MapMcp("/mcp").RequireAuthorization("McpErisimi");

// AREA rotası: /Admin/Hizmet/Duzenle/3  ->  Areas/Admin içindeki HizmetController.Duzenle(3)
// "{area:exists}" -> sadece gerçekten var olan bir area adıyla eşleşir.
// Varsayılan rotadan ÖNCE yazılmalı (rotalar sırayla denenir, ilk eşleşen kazanır).
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}");

// Varsayılan rota: /{controller}/{action}/{id?}
// Örnek: /Hayvan/Detay/5  ->  HayvanController.Detay(id: 5)
// Adres boşsa Home/Index çalışır.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
