# Gün 3 — Kimlik Doğrulama: Roller, Kayıt, Giriş (2026-12-03)

## Bugün ne yaptık?
1. `Program.cs`'e **Identity** eklendi (`AddIdentity`), şifre kuralları `sau` için gevşetildi, çerez ayarları yapıldı.
2. Middleware hattına `UseAuthentication()` eklendi (`UseAuthorization()`'dan **önce**).
3. `Models/Roller.cs`: rol adları sabit olarak tutuluyor (`Admin`, `Veteriner`, `Uye`).
4. `Data/VeriTohumlayici.cs`: uygulama açılırken migration'ları uygular, rolleri ve hesapları oluşturur:

   | Hesap | Şifre | Rol |
   |---|---|---|
   | b241200058@sakarya.edu.tr | sau | Admin |
   | ayse.yilmaz@vetklinik.com | vet123 | Veteriner (Dr. Ayşe Yılmaz kaydına bağlı) |
   | mehmet.kaya@vetklinik.com | vet123 | Veteriner |
   | zeynep.demir@vetklinik.com | vet123 | Veteriner |
   | uye@ornek.com | uye123 | Uye. "Pamuk" adlı kedisi ve 2 aşı kaydı var. |

5. `ViewModels/GirisViewModel.cs`, `KayitViewModel.cs`: form verileri.
6. `Controllers/HesapController.cs`: Kayit, Giris, Cikis, ErisimEngellendi.
7. Görünümler: `Views/Hesap/*.cshtml`, menüde `_GirisPartial.cshtml` (giriş yapan kişinin adı ve rolü).
8. Razor'ın Türkçe karakterleri `&#xF6;` gibi kodlaması kapatıldı (`WebEncoderOptions`).

Test edilenler: 3 rol için giriş, yanlış şifre, kayıt, aynı e-posta ile ikinci kayıt, şifre tekrarı uyuşmazlığı, çıkış, token'sız POST'un reddedilmesi (400) ve dış siteye yönlendirme denemesinin engellenmesi.

## Kavramlar

### 1. Authentication ve Authorization
| | Authentication (Kimlik doğrulama) | Authorization (Yetkilendirme) |
|---|---|---|
| Soru | **Kimsin?** | **Bunu yapmaya iznin var mı?** |
| Örnek | E-posta + şifre ile giriş | Sadece Admin hizmet silebilir |
| Kodda | `UseAuthentication()`, `PasswordSignInAsync` | `UseAuthorization()`, `[Authorize(Roles = "Admin")]` |
| Başarısız olursa | 401 → giriş sayfasına yönlendirme | 403 → "Erişim Engellendi" sayfası |

Havalimanı benzetmesi: Pasaport kontrolü authentication'dır. Biniş kartındaki "Business" yazısının seni business salonuna sokması authorization'dır.

### 2. ASP.NET Core Identity
Kullanıcı yönetimi için hazır bir kütüphane. Tekerleği yeniden icat etmemek için kullanıyoruz: şifre hash'leme, oturum çerezi, roller ve hesap kilitleme hazır geliyor.
- `UserManager<Kullanici>`: kullanıcı oluştur (`CreateAsync`), bul (`FindByEmailAsync`), role ekle (`AddToRoleAsync`).
- `SignInManager<Kullanici>`: giriş yap (`PasswordSignInAsync`), çıkış yap (`SignOutAsync`).
- `RoleManager<IdentityRole>`: rol oluştur (`CreateAsync`), var mı bak (`RoleExistsAsync`).
- Tablolar: `AspNetUsers` (kullanıcılar), `AspNetRoles` (roller), `AspNetUserRoles` (kim hangi rolde, **çoka-çok ara tablo**).

### 3. Şifre hash'leme
Şifre veritabanında **asla** düz metin olarak durmaz. `AspNetUsers.PasswordHash` sütununda `AQAAAAIAAYag...` gibi bir değer görürsün.
- **Hash** tek yönlü bir fonksiyondur. `sau`'dan hash üretmek kolaydır ama hash'ten `sau`'yu geri bulmak pratikte imkânsızdır.
- Giriş yaparken girilen şifre tekrar hash'lenir ve kayıtlı hash ile **karşılaştırılır**.
- **Salt** (tuz): Her kullanıcıya rastgele bir ek değer eklenir. Bu sayede aynı şifreyi kullanan iki kişinin hash'i bile farklı olur. SSMS'te bak: üç veterinerin şifresi de `vet123` ama hash'leri farklı.
- Neden önemli? Veritabanı çalınsa bile şifreler açığa çıkmaz.

### 4. Cookie (çerez) ile oturum
HTTP **durumsuzdur** (stateless). Sunucu, her isteğin kimden geldiğini kendiliğinden hatırlamaz.
1. Giriş başarılı olunca sunucu tarayıcıya **şifrelenmiş bir kimlik çerezi** gönderir: `.AspNetCore.Identity.Application`.
2. Tarayıcı sonraki **her istekte** bu çerezi otomatik olarak geri gönderir.
3. `UseAuthentication()` çerezi çözer, `User` nesnesini doldurur (kim, hangi roller).
4. Çıkış yapılınca çerez silinir.
- Dene: F12 → Application → Cookies bölümünde çerezi gör. Çıkış yapınca kaybolduğunu izle.

### 5. Roller ve `[Authorize]`
- `[Authorize]`: Sadece giriş yapmış kullanıcılar girebilir.
- `[Authorize(Roles = Roller.Admin)]`: Sadece Admin rolündekiler girebilir (Gün 4'te admin panelinde kullanacağız).
- `User.IsInRole("Admin")`: View veya controller içinde rol kontrolü yapar (menüde rol rozetini böyle gösteriyoruz).
- Kayıt sayfasından gelen herkes **Uye** rolü alır. Admin ve Veteriner hesaplarını sadece Admin açabilir. Aksi halde biri kendini admin yapabilirdi.

### 6. ViewModel ve over-posting
Formu doğrudan `Kullanici` entity'sine bağlamıyoruz, ayrı bir `KayitViewModel` kullanıyoruz:
- Formda olup veritabanında olmayan alanlar var (`SifreTekrar`, `BeniHatirla`).
- Entity'de olup formdan **gelmemesi gereken** alanlar var (`PasswordHash`, `EmailConfirmed`...).
- **Over-posting**: Entity'yi doğrudan bağlasaydık, kötü niyetli biri isteğe `EmailConfirmed=true` gibi alanlar ekleyip değiştirebilirdi.

### 7. Doğrulama (Validation): istemci + sunucu
- **İstemci tarafı**: `[Required]`, `[EmailAddress]`, `[Compare]` gibi kurallardan HTML'e `data-val-*` nitelikleri üretilir. `_ValidationScriptsPartial` (jQuery Validation) bunları okuyup formu **göndermeden önce** tarayıcıda kontrol eder. Kullanıcı hızlı geri bildirim alır.
- **Sunucu tarafı**: `if (!ModelState.IsValid) return View(model);`. JavaScript kapatılabilir ya da istek elle gönderilebilir. Bu yüzden **asıl güvenlik sunucudadır**. Testte 6. maddede şifre uyuşmazlığını JS olmadan gönderdik ve sunucu yakaladı.

### 8. CSRF ve Anti-Forgery Token
**CSRF** (Cross-Site Request Forgery): Sen sitemizde girişliyken kötü bir site, gizli bir formla senin adına bizim sitemize istek gönderir. Tarayıcı çerezini otomatik eklediği için istek "senden" geliyormuş gibi görünür.
- **Koruma**: `asp-action`'lı her form gizli bir `__RequestVerificationToken` alanı içerir. `[ValidateAntiForgeryToken]` bu token'ı kontrol eder. Kötü site bu token'ı bilemez. Testte token'sız istek **400** ile reddedildi.
- Çıkış işleminin de POST olmasının sebebi bu. GET olsaydı `<img src="/Hesap/Cikis">` gibi basit bir etiket bile oturumu kapatabilirdi.

### 9. Diğer güvenlik detayları
- **Açık yönlendirme (open redirect)**: Girişten sonra `DonusUrl`'ye gidiyoruz. Ama `Url.IsLocalUrl()` kontrolü yapıyoruz. `?ReturnUrl=https://kotu-site.com` verilirse ana sayfaya gidilir (testte doğrulandı).
- **Belirsiz hata mesajı**: "E-posta yok" ya da "şifre yanlış" ayrı ayrı söylenmiyor, sadece "E-posta veya şifre hatalı" deniyor. Böylece saldırgan hangi e-postaların kayıtlı olduğunu öğrenemez.
- **Post-Redirect-Get (PRG)**: Başarılı POST'tan sonra `RedirectToAction`. Kullanıcı F5'e basınca form tekrar gönderilmez.
- **TempData**: Yönlendirmeden sonraki sayfaya tek seferlik mesaj taşır ("Kaydınız oluşturuldu").

### 10. Seed neden HasData değil de VeriTohumlayici?
- Kullanıcı şifresinin **hash'lenmesi** gerekiyor. Bunu `UserManager` yapar, `HasData` (migration) yapamaz.
- Kod "yoksa oluştur" mantığıyla yazıldı. Uygulama kaç kez açılırsa açılsın aynı kullanıcı iki kez eklenmez (**idempotent**).
- `MigrateAsync()`: Bekleyen migration'ları açılışta uygular. Projeyi klonlayan kişi sadece `dotnet run` ile çalıştırabilir.
- `CreateScope()`: DbContext "Scoped" bir servistir (istek başına bir tane). Açılışta HTTP isteği olmadığı için kapsamı kendimiz açıyoruz.

## Hocanın sorabileceği sorular
1. **Authentication ile authorization farkı nedir?**
   Authentication "kimsin" sorusudur (giriş). Authorization "yetkin var mı" sorusudur (rol kontrolü). Kim olduğun bilinmeden yetkin kontrol edilemeyeceği için `UseAuthentication`, `UseAuthorization`'dan önce gelir.
2. **Şifreler veritabanında nasıl saklanıyor?**
   Tuzlanmış (salt) hash olarak. Identity, PBKDF2 algoritmasını kullanıyor. Aynı şifrenin bile hash'i farklı çıkıyor. SSMS'te gösterebilirim.
3. **Admin şifresi "sau" nasıl kabul edildi?**
   `Program.cs`'te Identity'nin şifre kurallarını bilerek gevşettim (`RequiredLength = 3` vb.), çünkü ödev bunu istiyor.
4. **Admin hesabı nereden geliyor?**
   `VeriTohumlayici.TohumlaAsync` uygulama açılırken yoksa oluşturuyor ve Admin rolüne ekliyor.
5. **Kayıt olan biri kendini admin yapabilir mi?**
   Hayır. Kayıt action'ı herkesi sabit olarak `Roller.Uye` rolüne ekliyor. Formda rol alanı yok, ViewModel'de de yok.
6. **Kullanıcının giriş yaptığını sonraki isteklerde nasıl biliyorsunuz?**
   Girişte tarayıcıya şifrelenmiş bir kimlik çerezi yazılıyor. Tarayıcı bunu her istekte gönderiyor, `UseAuthentication` çözüp `User` nesnesini dolduruyor.
7. **`[ValidateAntiForgeryToken]` ne işe yarar?**
   CSRF saldırısını engeller. Form içindeki gizli token ile çerezdeki token eşleşmezse istek 400 ile reddedilir.
8. **İstemci tarafı doğrulama varken sunucu tarafı neden gerekli?**
   İstemci tarafı atlatılabilir (JS kapatılabilir, istek Postman ile gönderilebilir). Güvenlik sunucuda sağlanır. İstemci tarafı sadece kullanıcı deneyimi içindir.
9. **Çıkış neden GET değil de POST?**
   GET ile yapılsaydı başka bir site bir resim etiketiyle bile kullanıcının oturumunu kapatabilirdi. POST + anti-forgery token bunu engeller.

## Kendin dene
- [ ] `dotnet run --project VeterinerKlinik`, ardından http://localhost:5184 adresine git. Admin, veteriner ve üye hesaplarıyla sırayla giriş yap. Menüdeki rol rozetini gör.
- [ ] Kayıt formunda e-postayı boş bırakıp "Üye Ol"a bas. Sayfa **yenilenmeden** hata çıkar (istemci tarafı). F12 → Network sekmesinde istek gitmediğini gör.
- [ ] F12 → Elements'te bir input'u incele. `data-val-required="E-posta zorunludur."` niteliklerini bul.
- [ ] F12 → Application → Cookies: girişten sonra `.AspNetCore.Identity.Application` çerezini bul, sil ve sayfayı yenile. Çıkış yapmış gibi olursun.
- [ ] SSMS'te çalıştır:
  ```sql
  SELECT u.Email, r.Name AS Rol, u.PasswordHash
  FROM AspNetUsers u
  JOIN AspNetUserRoles ur ON ur.UserId = u.Id
  JOIN AspNetRoles r      ON r.Id = ur.RoleId;
  ```
  Üç veterinerin şifresi aynı (`vet123`) ama hash'leri farklı. Neden? (İpucu: salt)
- [ ] Uygulama çalışırken adres çubuğuna `http://localhost:5184/Hesap/Giris?ReturnUrl=https://google.com` yaz ve giriş yap. Google'a değil, ana sayfaya gittiğini gör (`Url.IsLocalUrl` koruması).
- [ ] (Gün 4'ten sonra) `Program.cs`'te `UseAuthentication()` satırını geçici olarak `UseAuthorization()`'ın **altına** taşı. Admin olarak giriş yapmışken admin paneline girmeyi dene. Ne oluyor, neden? Sonra geri al.
