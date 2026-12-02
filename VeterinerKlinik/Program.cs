// =====================================================================
// Program.cs  ->  Uygulamanın giriş noktası.
// İki bölümden oluşur:
//   1) builder.Services... : Servis kaydı (Dependency Injection konteynerine
//      "bu sınıflara ihtiyaç olursa nasıl oluşturulacağını" söyleriz).
//   2) app.Use... / app.Map... : Middleware hattı (pipeline). Gelen her HTTP
//      isteği bu satırlardan YUKARIDAN AŞAĞIYA sırayla geçer. Sıra önemlidir!
// =====================================================================

using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;

var builder = WebApplication.CreateBuilder(args);

// ---------- 1) SERVİS KAYDI (DI) ----------
// MVC'nin Controller + View (Razor) altyapısını ekler.
builder.Services.AddControllersWithViews();

// Veritabanı: UygulamaDbContext'i DI konteynerine kaydediyoruz.
// Bağlantı dizesi appsettings.json içindeki "ConnectionStrings:VarsayilanBaglanti"dan okunur.
// Artık bir controller constructor'ında UygulamaDbContext isterse, ASP.NET Core onu
// her HTTP isteği için bir kez oluşturup verir (Scoped yaşam süresi).
var baglantiDizesi = builder.Configuration.GetConnectionString("VarsayilanBaglanti")
    ?? throw new InvalidOperationException("Bağlantı dizesi 'VarsayilanBaglanti' bulunamadı.");
builder.Services.AddDbContext<UygulamaDbContext>(options => options.UseSqlServer(baglantiDizesi));

var app = builder.Build();

// ---------- 2) MIDDLEWARE HATTI ----------
if (!app.Environment.IsDevelopment())
{
    // Canlı ortamda hata olursa kullanıcıya ayrıntı yerine /Home/Error sayfası gösterilir.
    app.UseExceptionHandler("/Home/Error");
    // HSTS: tarayıcıya "bu siteye hep HTTPS ile gel" der.
    app.UseHsts();
}

app.UseHttpsRedirection();   // http:// isteklerini https:// adresine yönlendirir.
app.UseRouting();            // URL'ye bakıp hangi controller/action'a gideceğini belirler.

app.UseAuthorization();      // [Authorize] etiketlerini kontrol eder (Gün 3'te Authentication da eklenecek).

app.MapStaticAssets();       // wwwroot içindeki css/js/resim dosyalarını sunar.

// Varsayılan rota: /{controller}/{action}/{id?}
// Örnek: /Hayvan/Detay/5  ->  HayvanController.Detay(id: 5)
// Adres boşsa Home/Index çalışır.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
