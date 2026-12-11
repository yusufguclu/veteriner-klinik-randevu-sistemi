# CLAUDE.md — Proje Bağlamı (her yeni sohbette önce bunu oku)

## Kim, ne?
- Öğrenci: Muhammed Yusuf Güçlü · b241200058 · Web Programlama A grubu · bireysel proje
- Ödev: Sakarya Üni. Web Programlama 2026-2027 Güz — **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**
- GitHub: https://github.com/yusufguclu/veteriner-klinik-randevu-sistemi (public olmalı)
- Admin hesabı (ödev şartı): `b241200058@sakarya.edu.tr` / şifre `sau`

## Çalışma kuralları — ÇOK ÖNEMLİ
- Amaç kodun **mantığını öğrenmek**. Sunumda yüz yüze soru soruluyor, "açıklanamayan kod puan almaz". Bu yüzden:
  - Her adımı Türkçe, sade dille, **neyi NEDEN** yaptığımızı anlatarak yap.
  - Gereksiz soyutlama YOK (Repository, CQRS, MediatR, AutoMapper kullanma). Basit ve savunulabilir kod.
  - Kodda kısa Türkçe açıklama yorumları bırak (özellikle yeni kavramların ilk geçtiği yerde).
  - Her çalışma gününün sonunda `notlar/gun-XX-*.md` dosyasını yaz/güncelle:
    o gün öğrenilmesi gereken kavramlar, hocanın sorabileceği sorular + cevapları, kendi kendine denemeler.
  - `notlar/kavram-listesi.md` içindeki ilgili maddeleri güncel tut.
- Öğrenci bazen PC başında olmayabilir, uzaktan çalışabilir; bu dosya + `notlar/` tek hafıza kaynağıdır.
  Her gün bitince "İlerleme" tablosunu güncelle.

## Ödevden kritik kurallar
- **10 farklı günde en az 10 commit** (tarih geri alınmaz). İlk commit README.md içerir (yapıldı).
- Bağlantı dizesi parolaları / API anahtarları / token imza anahtarları repoya girmez → `dotnet user-secrets`.
- Rapor = kök dizindeki README.md (ER diyagramı, ekran görüntüleri, API istek/cevap örneği, MCP istemci ekran görüntüsü).
- En az 3 rol: Admin, Veteriner, Uye. Rol bazlı yetki + **sahiplik kontrolü** (id değiştirerek başkasının verisi görülemez).
- Tam CRUD: Hizmet, Veteriner, EvcilHayvan, AsiKaydi, Randevu. Validation hem istemci hem sunucu.
- REST API: DTO döner, doğru durum kodları (200/201/400/404), LINQ filtreleme.
- MCP sunucusu: ≥3 araç, ≥1 tanesi veri yazar; yetkilendirme ile korunur; yalnızca ilgili kullanıcının verisini döner.

## Teknik kararlar (değiştirmeden önce öğrenciye sor)
- .NET 10, tek proje: `VeterinerKlinik/` (+ `VeterinerKlinik.slnx`). Tek klinik (ödev kabul ediyor).
- Veritabanı: **SQL Server LocalDB** (`(localdb)\MSSQLLocalDB`), öğrenci SSMS ile inceliyor. EF Core Code First + Migration.
- Katmanlar: `Controllers` (MVC) · `Controllers/Api` (REST) · `Mcp` (MCP araçları) → hepsi `Services/` sınıflarını çağırır.
  **İş kuralları ve sahiplik kontrolü yalnızca Services içinde** (servis metodları currentUserId alır).
- Identity: kendi `HesapController`'ımız (UserManager/SignInManager), Türkçe rotalar `/Hesap/Giris|Kayit|Cikis|ErisimEngellendi`. Şifre kuralları `sau` için gevşetildi.
- Admin paneli: `Areas/Admin`. Veteriner paneli: `Areas/Veteriner` (veya rol bazlı controller).
- Randevu çakışması: `yeniBas < eskiBitis && eskiBas < yeniBitis`, sadece Bekliyor/Onaylandı randevular,
  hizmet süresi dahil, hekimin müsaitlik aralığı içinde olmalı. Randevu, süre ve ücretin kopyasını saklar.
- MCP: `ModelContextProtocol.AspNetCore` (sürümü o gün NuGet'ten doğrula). MCP ucu Bearer token ile korunur,
  kullanıcı kimliği token'dan alınır (araç parametresi olarak userId ASLA alınmaz). Test: MCP Inspector.
- Commit mesajları Türkçe. **Commit mesajlarına `Co-Authored-By: Claude` veya benzeri hiçbir yapay zekâ satırı EKLENMEZ** (öğrencinin kesin isteği).

## Yol haritası ve ilerleme
| Gün | Konu | Durum | Tarih |
|---|---|---|---|
| 1 | Repo, README, .NET 10 MVC iskeleti, notlar | ✅ | 2026-12-01 |
| 2 | Entity modelleri, DbContext, LocalDB, ilk migration, seed | ✅ | 2026-12-02 |
| 3 | Identity: roller, admin seed, kayıt/giriş (HesapController) | ✅ | 2026-12-03 |
| 4 | Admin paneli: Hizmet + Veteriner CRUD, müsaitlik, veteriner-hizmet | ✅ | 2026-12-04 |
| 5 | Üye: EvcilHayvan + AsiKaydi CRUD, sahiplik kontrolü | ✅ | 2026-12-08 |
| 6 | RandevuService: müsaitlik + çakışma kontrolü + üye randevu al/listele/iptal | ✅ | 2026-12-11 |
| 7 | Onay/red (hekim+admin), veteriner paneli, muayene notu (Tamamlandı), admin randevu listesi | ⏳ | |
| 8 | REST API + DTO + LINQ raporları + jQuery AJAX | ⏳ | |
| 9 | MCP sunucusu (3 araç) + token yetkilendirme + Inspector | ⏳ | |
| 10 | Validation cilası, Bootstrap tema, README raporu (ER, ekran görüntüleri), **CLAUDE.md ve notlar/ repodan çıkarılır** (yerelde yedeklenir; teslimden ÖNCE) | ⏳ | |

Bir gün bittiğinde: tabloyu güncelle, `notlar/gun-XX` yaz, build al, uygulamayı çalıştırıp kontrol et, commit at.

## Mevcut durum (kod yapısı)
- `Models/`: Kullanici (IdentityUser), Klinik, Hizmet, Veteriner, Musaitlik, EvcilHayvan, AsiKaydi, Randevu, RandevuDurumu (enum)
- `Data/UygulamaDbContext.cs` (IdentityDbContext<Kullanici>): ilişkiler, silme davranışları, seed (1 klinik, 6 hizmet, 3 hekim, 15 müsaitlik, 9 hekim-hizmet)
- `Data/Migrations/`: IlkKurulum. Veritabanı adı: VeterinerKlinikDb. Bağlantı dizesi: appsettings.json "VarsayilanBaglanti"
- `Models/Roller.cs`: rol sabitleri (Admin, Veteriner, Uye) — rol adı string olarak elle yazılmaz, `Roller.X` kullanılır.
- `Data/VeriTohumlayici.cs`: açılışta MigrateAsync + roller + hesaplar ("yoksa oluştur"). Deneme hesapları:
  admin `b241200058@sakarya.edu.tr`/`sau` · hekimler `ayse.yilmaz|mehmet.kaya|zeynep.demir@vetklinik.com`/`vet123`
  (Veteriner Id 1-3'e bağlı) · üye `uye@ornek.com`/`uye123` (kedisi "Pamuk" + 2 aşı kaydı).
- `ViewModels/`: GirisViewModel, KayitViewModel. `Views/Shared/_GirisPartial.cshtml`: menüde ad + rol + çıkış.
- Layout `TempData["Mesaj"]` varsa yeşil uyarı gösterir (PRG sonrası mesajlar için bunu kullan).
- Program.cs: WebEncoderOptions UnicodeRanges.All (Türkçe karakterler kodlanmasın).
- `Services/` (AddScoped, interface YOK): `IslemSonucu` (Basarili/Hata; iş kuralı ihlalleri exception değil bununla döner),
  `HizmetService`, `VeterinerService` (hesap açma, hizmet çoka-çok güncelleme, müsaitlik kuralları: bitiş>başlangıç,
  klinik saatleri içinde, aynı gün çakışma yok), `KlinikService` (tek satır klinik + panel özeti).
- `Areas/Admin/`: `AdminTemelController` ([Area]+[Authorize(Roles=Admin)], tüm admin controller'ları bundan türer),
  Panel, Hizmet (entity + [Bind]), Veteriner (VeterinerFormViewModel; Detay sayfasında müsaitlik ekle/sil), Klinik.
  View'lar `_AdminLayout` (iç içe layout) kullanır. Silme: GET onay sayfası + POST `SilOnay` ([ActionName("Sil")]).
- Üye tarafı (Gün 5): `Controllers/UyeTemelController` ([Authorize(Roles=Uye)] + `KullaniciId` claim'den),
  `EvcilHayvanController` (Index/Detay/Ekle/Duzenle/Sil), `AsiKaydiController` (Ekle?hayvanId=/Duzenle/Sil; liste hayvan Detay'ında).
  `EvcilHayvanService`/`AsiKaydiService`: her metod kullaniciId alır, sorguda `SahipId == kullaniciId` (aşıda `a.EvcilHayvan.SahipId`).
  Başkasının kaydı = 404. `IslemSonucu.Bulunamadi(...)` → `KayitYok=true` (controller 404; API'de 404/400 ayrımı için).
  ViewModel'ler: `EvcilHayvanFormViewModel` (IFormFile Fotograf, DateOnly?/decimal? + [Required]), `AsiKaydiFormViewModel`.
  Fotoğraf: wwwroot/uploads/hayvanlar/<guid>.ext (gitignore'da), jpg/png/webp ≤2MB; `app.UseStaticFiles()` bu yüzden eklendi.
  Randevusu olan hayvan silinemez (Randevu→EvcilHayvan cascade). `EvcilHayvan.YasMetni()` metodu.
- Randevu (Gün 6): `RandevuService` — `UygunSaatlerAsync(vet,hizmet,tarih)` (15 dk adım), `OlusturAsync(hayvan,vet,hizmet,bas,kullaniciId)`
  → `(IslemSonucu, RandevuId)` (6 kural: sahiplik, hekim hizmeti veriyor, gelecek+aynı gün, çalışma aralığı içinde,
  hekim çakışması, hayvan çakışması; süre/ücret snapshot; Durum=Bekliyor), `UyeRandevulariAsync`, `IptalEtAsync`
  (sadece aktif + gelecek), `HizmetiVerenHekimlerAsync`. Aktif = Bekliyor/Onaylandı. Çakışma bellekte
  (`BitisZamani` SQL'e çevrilemez; o günün aktif randevuları çekilir). Liste ve kayıt aynı private yardımcıları kullanır.
  `RandevuController : UyeTemelController` — Index (Randevularım), Al GET (seçimler query string; ModelState.Clear) / POST, Iptal POST.
  `RandevuAlViewModel`. `Models/RandevuDurumuMetinleri` (extension: `Metin()`, `RozetSinifi()`).
  site.css: `.validation-summary-valid{display:none}` (asp-validation-summary="All" boş kutu göstermesin).
- Test: HttpClient (CookieContainer, AllowAutoRedirect=false) + MultipartFormDataContent ile dosya yükleme; PS'de
  `New-Object T -ArgumentList $a, ([string]$b)` (parantezsiz cast argüman modunda bozuluyor).
- Layout: `TempData["Mesaj"]` yeşil, `TempData["Hata"]` kırmızı. Menüde "Admin Paneli" linki sadece Admin'e.
- Kültür tr-TR sabit (UseRequestLocalization). decimal input'lar virgüllü ("750,50"); `_ValidationScriptsPartial`
  jQuery Validation number/range metodlarını virgülü kabul edecek şekilde ezer. TimeOnly input: `type="time"` + `value="HH:mm"`.
- Gün adları: `CultureInfo.CurrentCulture.DateTimeFormat.GetDayName(gun)`; hafta Pazartesi'den başlatılarak listelenir.
- Test yöntemi: uygulamayı arka planda başlat, PowerShell `Invoke-WebRequest` + WebSession ile anti-forgery token'ı
  sayfadan alıp form POST et. PS 5.1 betiklerini BOM'lu UTF-8 kaydet. Test verisini sonra sil.

## Komutlar
- İlk kurulum (yeni bilgisayar): `dotnet tool restore` → `dotnet ef database update --project VeterinerKlinik`
- Derle: `dotnet build` · Çalıştır: `dotnet run --project VeterinerKlinik` (http://localhost:5184)
- Migration: `dotnet ef migrations add <Ad> --project VeterinerKlinik` · `dotnet ef database update --project VeterinerKlinik`
