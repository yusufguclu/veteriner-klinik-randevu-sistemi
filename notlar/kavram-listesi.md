# ✅ Kavram Kontrol Listesi

Öğrendikçe `[ ]` → `[x]` yap. "Öğrendim" = bir arkadaşıma örnekle anlatabiliyorum.

## Gün 1 — Temel: Web nasıl çalışır, MVC, Git
- [ ] HTTP istek / cevap (request / response), GET ve POST farkı
- [ ] HTTP durum kodları (200, 201, 302, 400, 401, 403, 404, 500)
- [ ] MVC deseni: Model, View, Controller — kim ne iş yapar?
- [ ] Controller, Action, `IActionResult`, `return View()`
- [ ] Routing: `{controller=Home}/{action=Index}/{id?}`
- [ ] Razor (`.cshtml`), `@` sözdizimi, `_Layout`, `@RenderBody()`, `ViewData`
- [ ] `Program.cs`: servis kaydı (DI) ve middleware hattı (pipeline), sıralamanın önemi
- [ ] Dependency Injection (DI) — neden `new` yerine konteynerden isteriz?
- [ ] `wwwroot`, statik dosyalar, Bootstrap ve jQuery'nin yeri
- [ ] `appsettings.json`, `launchSettings.json`, ortam (Development / Production)
- [ ] Git: repo, commit, `.gitignore`, `bin/obj` neden repoya girmez, GitHub'a push

## Gün 2 — Veritabanı ve EF Core
- [ ] İlişkisel veritabanı: tablo, satır, Primary Key, Foreign Key
- [ ] İlişki türleri: bire-çok, çoka-çok (ara tablo)
- [ ] ORM nedir, Entity Framework Core ne yapar?
- [ ] Code First yaklaşımı ve Migration
- [ ] `DbContext`, `DbSet<T>`, navigation property
- [ ] Bağlantı dizesi (connection string), LocalDB, SSMS ile tabloları inceleme
- [ ] Seed data
- [ ] Enum (RandevuDurumu)

## Gün 3 — Kimlik ve yetki
- [ ] Authentication (kimsin?) vs Authorization (ne yapabilirsin?)
- [ ] ASP.NET Core Identity: `UserManager`, `SignInManager`, `RoleManager`
- [ ] Cookie tabanlı oturum
- [ ] Şifre hash'leme (neden düz metin saklanmaz)
- [ ] Roller ve `[Authorize(Roles = "...")]`
- [ ] Anti-forgery token (CSRF) — `[ValidateAntiForgeryToken]`
- [ ] ViewModel ve over-posting (formu entity'ye doğrudan bağlamamak)
- [ ] İstemci tarafı (jQuery Validation) ve sunucu tarafı (`ModelState.IsValid`) doğrulama
- [ ] Açık yönlendirme (open redirect) ve `Url.IsLocalUrl`
- [ ] Post-Redirect-Get ve `TempData`
- [ ] Partial view (`_GirisPartial`), `@inject`

## Gün 4-5 — CRUD ve güvenlik
- [ ] CRUD = Create, Read, Update, Delete; her birinin GET/POST action'ları
- [ ] Model binding, ViewModel kavramı (entity'yi doğrudan forma bağlamamak)
- [ ] Areas (Admin paneli)
- [ ] Tag Helper'lar (`asp-for`, `asp-action`, `asp-validation-for`)
- [ ] Post-Redirect-Get deseni
- [ ] **IDOR**: id değiştirerek başkasının verisine erişme açığı ve sahiplik kontrolü
- [ ] Servis katmanı: iş kuralları neden controller'da değil?
- [ ] DI yaşam süreleri: Scoped / Transient / Singleton
- [ ] `[Bind]` ile over-posting koruması; onay kutularının `List<int>`'e bağlanması
- [ ] EF: `Include`, `FindAsync`, `AnyAsync`, `Contains` (IN), change tracking, çoka-çok güncelleme
- [ ] İç içe layout, `@section`, partial form (DRY)
- [ ] Kültür (tr-TR): sayı/tarih biçimleri, `UseRequestLocalization`
- [ ] `NotFound()` (404), `BadRequest()` (400) dönüşleri
- [ ] Claim: kullanıcı Id'si çerezden (`ClaimTypes.NameIdentifier`), formdan/adresten ASLA
- [ ] Sahiplik kontrolü sorguda: `h.Id == id && h.SahipId == kullaniciId`; aşıda hayvan üzerinden (JOIN)
- [ ] Neden 403 değil 404? (kaydın varlığını ele vermemek)
- [ ] Gizli alan (hidden input) güvenilmez; POST'lar da korunmalı (sadece GET değil)
- [ ] Dosya yükleme: `IFormFile`, `enctype="multipart/form-data"`, uzantı/boyut kontrolü, Guid dosya adı (path traversal)
- [ ] `MapStaticAssets` vs `UseStaticFiles` (çalışma anında yüklenen dosyalar)
- [ ] Nullable + `[Required]` (`DateOnly?`), `type="date"`, `SelectList`, `<datalist>`
- [ ] Cascade silmenin tehlikesi: randevusu olan hayvanın silinmesini engellemek

## Gün 6-7 — Randevu mantığı
- [ ] Zaman aralığı çakışma formülü: `A < D && C < B`, neden `<` (uç uca randevular)
- [ ] Hizmet süresi dahil bitiş; çalışma aralığının TAMAMEN içinde olma
- [ ] Aktif randevu (Bekliyor/Onaylandı) — reddedilen/iptal edilen saati boşaltır
- [ ] Snapshot: süre ve ücretin randevuya kopyalanması
- [ ] Sayfadaki listeye güvenmeme: POST'ta tüm kuralları tekrar kontrol
- [ ] GET formu (arama) vs POST formu (kayıt); `ModelState.Clear()`
- [ ] EF'in çeviremediği hesaplanan özellik (`BitisZamani`) → günün kayıtlarını çekip bellekte karşılaştırma
- [ ] Extension method, `switch` ifadesi, tuple dönüş, `Expression<Func<T,bool>>`
- [ ] Race condition (aynı anda iki istek) ve çözüm yolları (transaction / kilit)
- [ ] LINQ: `Where`, `Any`, `Select`, `OrderBy`, `Include`
- [ ] async / await, `Task`
- [ ] Durum makinesi: Bekliyor → Onaylandı / Reddedildi → Tamamlandı

## Gün 8 — REST API
- [ ] REST nedir, MVC controller ile API controller farkı
- [ ] JSON, DTO ve neden entity döndürmüyoruz
- [ ] `Ok()`, `CreatedAtAction()`, `BadRequest()`, `NotFound()`
- [ ] LINQ ile gruplama: `GroupBy`, `Count`, `Sum`
- [ ] jQuery AJAX (`$.getJSON`) ile API'yi sayfadan çağırmak

## Gün 9 — MCP
- [ ] MCP (Model Context Protocol) nedir, REST'ten farkı
- [ ] Tool (araç) kavramı: ad, açıklama, parametre şeması
- [ ] Bearer token ile yetkilendirme
- [ ] MCP Inspector ile test

## Gün 10 — Kalite ve rapor
- [ ] DataAnnotations: `[Required]`, `[Range]`, `[StringLength]`, `[EmailAddress]`
- [ ] İstemci tarafı validation (jQuery Validation Unobtrusive) vs sunucu tarafı (`ModelState.IsValid`)
- [ ] ER diyagramı okuma/çizme
- [ ] User secrets — gizli bilgileri repoya koymamak
