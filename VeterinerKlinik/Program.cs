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
// MVC'nin Controller + View (Razor) altyapısını ekler.
builder.Services.AddControllersWithViews();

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
});

// Servis katmanı (iş kuralları). AddScoped: her HTTP isteği için BİR örnek oluşturulur
// ve o istek boyunca paylaşılır (DbContext de Scoped olduğu için servisler de Scoped olmalı).
builder.Services.AddScoped<HizmetService>();
builder.Services.AddScoped<VeterinerService>();
builder.Services.AddScoped<KlinikService>();
builder.Services.AddScoped<EvcilHayvanService>();
builder.Services.AddScoped<AsiKaydiService>();
builder.Services.AddScoped<RandevuService>();

var app = builder.Build();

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
