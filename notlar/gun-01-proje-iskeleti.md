# Gün 1 — Proje İskeleti (2026-12-01)

## Bugün ne yaptık?
1. `git init` ile depo açtık. **İlk commit** sadece `README.md` + `.gitignore` (ödev şartı: ilk commit'te README olmalı).
2. `dotnet new mvc` ile .NET 10 MVC projesini (`VeterinerKlinik/`) oluşturduk, bir çözüm (`.slnx`) dosyasına ekledik.
3. `Program.cs` dosyasına her satırı açıklayan Türkçe yorumlar ekledik, arayüzü Türkçeleştirdik.
4. Uygulamayı çalıştırıp `http://localhost:5184` adresinde ana sayfanın açıldığını gördük.

## Projedeki dosyalar ne işe yarıyor?
| Dosya / Klasör | Görevi |
|---|---|
| `Program.cs` | Uygulamanın başladığı yer. Servisler kaydedilir, istek hattı (middleware) kurulur. |
| `Controllers/HomeController.cs` | İstekleri karşılayan sınıf. Her public metod bir **action**. |
| `Views/Home/Index.cshtml` | `HomeController.Index()` action'ının göstereceği HTML (Razor). |
| `Views/Shared/_Layout.cshtml` | Tüm sayfaların ortak çerçevesi (menü, footer). Sayfa içeriği `@RenderBody()` yerine gelir. |
| `Views/_ViewStart.cshtml` | "Her view varsayılan olarak `_Layout`'u kullansın" der. |
| `Views/_ViewImports.cshtml` | Tüm view'larda geçerli `using` ve Tag Helper tanımları. |
| `Models/` | Veriyi temsil eden sınıflar (Gün 2'de dolacak). |
| `wwwroot/` | Tarayıcıya doğrudan gönderilen statik dosyalar: css, js, Bootstrap, jQuery. |
| `appsettings.json` | Ayarlar (Gün 2'de bağlantı dizesi buraya gelecek). |
| `Properties/launchSettings.json` | Geliştirirken hangi port ve ortamla (Development) çalışacağı. |
| `VeterinerKlinik.csproj` | Proje dosyası: hedef framework (`net10.0`), NuGet paketleri. |
| `.gitignore` | Git'in takip etmeyeceği dosyalar (`bin/`, `obj/`, kullanıcıya özel ayarlar). |

## Kavramlar

### 1. HTTP istek / cevap
Tarayıcı sunucuya bir **istek** gönderir (`GET /Home/Index`). Sunucu bir **cevap** döner: bir durum kodu (`200 OK`) ve içerik (HTML).
- **GET**: veri istemek (sayfayı göster). Adres çubuğuna yazılan her şey GET'tir.
- **POST**: veri göndermek (formu kaydet).
- Benzetme: Restoranda garsona sipariş vermek bir istek, gelen yemek ise cevaptır.

### 2. MVC deseni
| Parça | Görevi | Restoran benzetmesi |
|---|---|---|
| **Model** | Veri ve veriyle ilgili kurallar | Mutfaktaki malzemeler / tarif |
| **View** | Kullanıcının gördüğü ekran (HTML) | Tabaktaki sunum |
| **Controller** | İsteği alır, modeli kullanır, hangi view'ın gösterileceğine karar verir | Garson |

**Neden ayırıyoruz?** Her parça tek bir işe odaklanır. Tasarımcı view'ı değiştirirken veri mantığını bozmaz. Aynı veriyi farklı ekranlarda gösterebiliriz.

### 3. Routing (yönlendirme)
`pattern: "{controller=Home}/{action=Index}/{id?}"`
- `/Hayvan/Detay/5` → `HayvanController` sınıfının `Detay(int id)` metodu, `id = 5`
- `/` (boş) → varsayılanlar devreye girer → `HomeController.Index()`
- `id?` içindeki `?` → id isteğe bağlı.

### 4. Program.cs — iki bölüm
1. **Servis kaydı (Dependency Injection):** `builder.Services.Add...()`
   Uygulamaya "şu sınıflara ihtiyaç duyulursa nasıl oluşturacağını bil" deriz. İleride `builder.Services.AddDbContext<...>()` ve `builder.Services.AddScoped<RandevuService>()` yazacağız.
   - **Neden DI?** Controller kendi bağımlılığını `new` ile oluşturmaz, constructor'ında ister. Böylece sınıflar birbirine sıkı sıkıya bağlı olmaz, test etmek ve değiştirmek kolaylaşır.
2. **Middleware hattı:** `app.Use...()`
   Gelen her istek bu satırlardan **sırayla** geçer, cevap da ters sırayla geri döner. Havalimanındaki güvenlik noktaları gibi düşün: önce kimlik kontrolü, sonra bagaj kontrolü.
   - **Sıra neden önemli?** Örneğin `UseAuthentication()` (kimsin?) mutlaka `UseAuthorization()`'dan (yetkin var mı?) önce gelmeli. Kim olduğunu bilmeden yetkiyi kontrol edemezsin.

### 5. Razor ve Layout
- `.cshtml` = HTML + C#. `@` işaretinden sonra C# yazılır: `@DateTime.Now`, `@foreach (...)`.
- `ViewData["Title"] = "Ana Sayfa";` → view'dan layout'a sayfa başlığını taşır.
- `_Layout.cshtml` içindeki `@RenderBody()`, her sayfanın kendi içeriğinin yerleştirildiği boşluktur.
- `asp-controller="Home" asp-action="Index"` bir **Tag Helper**'dır. Linki elle yazmak yerine route'tan üretir, böylece route değişse bile link bozulmaz.

### 6. Git ve GitHub
- **Repo (depo):** projenin tüm geçmişini tutan klasör (`.git`).
- **Commit:** projenin o anki durumunun açıklamalı bir fotoğrafı. Geri dönülebilir.
- **`.gitignore`:** `bin/` ve `obj/` derleme çıktılarıdır, her bilgisayarda yeniden üretilir. Bu yüzden repoya konmaz.
- **Push:** yerel commit'leri GitHub'a göndermek.
- **Ödev şartı:** 10 farklı günde commit. Her çalışma gününün sonunda en az 1 anlamlı commit atacağız.

## Hocanın sorabileceği sorular
1. **MVC nedir, neden kullandınız?**
   Uygulamayı Model (veri), View (görünüm) ve Controller (akış kontrolü) olarak üçe ayıran bir desen. Sorumluluklar ayrıldığı için kod daha düzenli olur ve bakımı kolaylaşır.
2. **Tarayıcıya `/Home/Index` yazınca ne olur?**
   İstek middleware hattından geçer. Routing, `HomeController`'ın `Index` action'ını bulur. Action `View()` döner, Razor `Index.cshtml`'i `_Layout` içine yerleştirip HTML üretir ve cevap 200 koduyla tarayıcıya gider.
3. **`Program.cs`'te ne var?**
   Servis kayıtları (DI konteyneri) ve middleware hattı.
4. **Middleware sırası değişirse ne olur?**
   Örneğin Authorization, Authentication'dan önce gelirse kullanıcı henüz tanınmadan yetki kontrolü yapılır ve giriş yapmış kullanıcı bile "yetkisiz" sayılır.
5. **`wwwroot` ne işe yarar?**
   Statik dosyaların (css, js, resim) bulunduğu, tarayıcının doğrudan erişebildiği tek klasör.
6. **`bin` ve `obj` klasörleri neden GitHub'da yok?**
   Derleme çıktısıdırlar, `dotnet build` ile her yerde yeniden üretilirler. `.gitignore` bu yüzden onları dışarıda tutar.

## Kendin dene (sonra `git restore .` ile geri al)
- [ ] `HomeController`'a `public IActionResult Hakkinda() { return View(); }` ekle ve `Views/Home/Hakkinda.cshtml` oluştur. `/Home/Hakkinda` adresine git.
- [ ] View dosyasını oluşturmadan action'ı çağır. Hata mesajında view'ı hangi klasörlerde aradığını gör.
- [ ] `Index.cshtml` içine `<p>Saat: @DateTime.Now</p>` yaz, sayfayı yenile.
- [ ] `Program.cs`'teki route'ta `controller=Home` kısmını değiştir ve ana sayfanın ne olduğunu gözlemle.
- [ ] Tarayıcıda F12 → Network sekmesini aç, sayfayı yenile. İsteği, durum kodunu (200) ve css/js dosyalarının ayrı istekler olduğunu gör.

## Uygulamayı nasıl çalıştırırım?
```powershell
cd C:\projeler\web-projesi-mvc-veteriner
dotnet run --project VeterinerKlinik
```
Ardından tarayıcıda http://localhost:5184 adresine git. Durdurmak için terminalde `Ctrl + C`.
