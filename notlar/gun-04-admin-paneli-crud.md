# Gün 4 — Admin Paneli, CRUD ve Servis Katmanı (2026-12-04)

## Bugün ne yaptık?
1. **Servis katmanı** (`Services/`): `HizmetService`, `VeterinerService`, `KlinikService` + sonuç sınıfı `IslemSonucu`.
2. **Admin area** (`Areas/Admin/`):
   - `AdminTemelController`: `[Area("Admin")]` + `[Authorize(Roles = "Admin")]`, bütün admin controller'ları bundan türer.
   - `PanelController` (özet sayılar), `HizmetController` (CRUD), `VeterinerController` (CRUD + çalışma saatleri), `KlinikController` (klinik bilgileri).
   - `_AdminLayout`: ana layout'un içine yerleşen, admin sekmelerini gösteren **iç içe layout**.
3. `Program.cs`: servis kayıtları (`AddScoped`), area rotası, **tr-TR kültür** ayarı.
4. `_ValidationScriptsPartial`: jQuery Validation virgüllü ondalığı kabul edecek şekilde düzenlendi (`750,50`).
5. Menüye sadece Admin'in gördüğü "Admin Paneli" linki eklendi. Layout `TempData["Hata"]` mesajlarını kırmızı gösteriyor.

**Test edilen 24 senaryo:** girişsiz kullanıcı ve Üye admin paneline giremiyor; hizmet ekleme, düzenleme ve silme; virgüllü ücret; geçersiz form; 404; hekim ekleme (hizmetler ve giriş hesabıyla); aynı e-postanın reddi; çalışma saati ekleme (çakışma, bitişik aralık, klinik saatleri dışı, ters saat); hizmet seçimini değiştirme; randevusu olan hizmet ya da hekimin silinememesi; hekim silinince hesabının da silinmesi; token'sız silme isteğinin reddi.

## Admin paneli sayfaları
| Adres | Ne yapar |
|---|---|
| `/Admin` | Özet: hizmet, hekim, üye, hayvan, bekleyen randevu sayıları |
| `/Admin/Hizmet` | Hizmet listesi → Ekle / Düzenle / Sil |
| `/Admin/Veteriner` | Hekim listesi → Ekle / Düzenle / Sil |
| `/Admin/Veteriner/Detay/1` | Hekimin haftalık çalışma saatleri (ekle/sil) |
| `/Admin/Klinik/Duzenle` | Klinik adı, adresi, açılış/kapanış saati |

## Kavramlar

### 1. CRUD ve GET/POST çifti
| İşlem | GET (formu göster) | POST (formu işle) | SQL |
|---|---|---|---|
| **C**reate | `Ekle()` boş form | `Ekle(model)` → `Add` + `SaveChanges` | INSERT |
| **R**ead | `Index()` liste, `Detay(id)` | — | SELECT |
| **U**pdate | `Duzenle(id)` dolu form | `Duzenle(id, model)` | UPDATE |
| **D**elete | `Sil(id)` onay sayfası | `SilOnay(id)` | DELETE |

- **Silme neden GET ile yapılmaz?** GET "sadece oku" demektir. Tarayıcı ön yüklemesi, arama motoru botu ya da bir `<img>` etiketi GET isteği atabilir. Silme GET olsaydı veri kazara silinirdi.
- `[HttpPost, ActionName("Sil")]`: URL aynı kalır (`/Admin/Hizmet/Sil/3`), ama C#'ta aynı parametreli iki metod olamayacağı için metodun adı `SilOnay`.

### 2. Servis katmanı (iş kuralları tek yerde)
```
Controller  →  Service  →  DbContext  →  Veritabanı
(isteği al,     (kurallar:     (SQL'e çevir)
 sonucu göster)  "randevusu olan silinemez")
```
- **Neden?** Aynı kuralları ileride REST API (Gün 8) ve MCP (Gün 9) de kullanacak. Kural controller'da olsaydı üç yere kopyalamamız gerekirdi. Ödev de "iş kuralları tek yerde yazılmalı" diyor.
- **IslemSonucu**: "Randevusu olduğu için silinemez" bir program hatası değil, beklenen bir durum. Exception fırlatmak yerine `IslemSonucu.Basarisiz("...")` döndürüyoruz. Controller bu mesajı `ModelState.AddModelError` ile ekranda gösteriyor.
- **`AddScoped<HizmetService>()`**: Her HTTP isteği için bir servis örneği oluşturulur. DbContext de Scoped olduğu için servis de Scoped olmalı.
  - Singleton olsaydı: tüm kullanıcılar tek bir DbContext'i paylaşırdı. Bu hatalı ve güvensiz olurdu.
  - Transient olsaydı: her istendiğinde yeni bir örnek oluşurdu.
- Interface (`IHizmetService`) kullanmadık. DI somut sınıflarla da çalışır, proje küçük olduğu için sade tuttuk. Büyük projelerde test edilebilirlik için interface tercih edilir.

### 3. Areas
Büyük bir uygulamayı bölümlere ayırır: `Areas/Admin/Controllers`, `Areas/Admin/Views`.
- `[Area("Admin")]` etiketi controller'ı area'ya bağlar.
- `Program.cs`'teki `{area:exists}/{controller=Panel}/{action=Index}/{id?}` rotası, varsayılan rotadan **önce** yazıldı. Rotalar sırayla denenir ve ilk eşleşen kazanır.
- Link verirken: `asp-area="Admin" asp-controller="Hizmet"`. Ana sitedeki linklerde `asp-area=""` yazıyoruz, yoksa admin sayfasındayken link de admin area'ya gider.

### 4. Yetkilendirme: `[Authorize(Roles = ...)]` ve kalıtım
- `AdminTemelController`'a bir kez yazılan etiketler bütün alt sınıflara geçer. Yeni bir admin controller'a etiketi koymayı **unutma** riski kalmaz.
- Girişsiz kullanıcı `/Hesap/Giris?ReturnUrl=/Admin` sayfasına gider (401 davranışı). Üye ise `/Hesap/ErisimEngellendi` sayfasına gider (403 davranışı).
- **Menüdeki linki gizlemek güvenlik DEĞİLDİR.** Adresi bilen biri yine yazabilir. Asıl koruma controller'daki `[Authorize]`.

### 5. Model binding ve `[Bind]`
- Form alanlarının `name` değerleri, action parametresindeki sınıfın property'lerine otomatik eşlenir.
- `[Bind("Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet`: Formdan **sadece** bu alanlar alınır (over-posting koruması). Hizmet'te hassas alan yok ve sayfaya sadece Admin erişiyor, bu yüzden entity'yi doğrudan bağladık.
- Veteriner formu için **ViewModel** kullandık, çünkü entity'de olmayan alanlar var: onay kutuları ve hesap için e-posta/şifre.
- **Onay kutusu → `List<int>`**: Hepsi aynı `name="SeciliHizmetIdleri"` değerine sahip. İşaretlenenler `SeciliHizmetIdleri=1&SeciliHizmetIdleri=3` olarak gider, model binding bunu listeye çevirir.

### 6. EF Core: Include, Find, çoka-çok güncelleme
- `Include(v => v.Hizmetler)`: İlişkili veriyi aynı sorguda getirir (JOIN). Yazılmazsa `v.Hizmetler` boş gelir.
- `FindAsync(id)`: Primary key ile tek kayıt getirir.
- `AnyAsync(...)`: "En az bir kayıt var mı?" sorusu. SQL'de `EXISTS` olur ve tüm satırları çekmediği için hızlıdır.
- `Where(h => idler.Contains(h.Id))`: SQL'de `WHERE Id IN (1,3,5)` olur.
- **Çoka-çok güncelleme**: `veteriner.Hizmetler.Clear()` ile listeyi boşaltıp seçilenleri ekliyoruz. EF farkı kendisi hesaplar: ara tablodan kaldırılanları DELETE, yenileri INSERT eder.
- **Change tracking**: `FindAsync` ile gelen nesnenin alanını değiştirip `SaveChangesAsync` dediğimizde EF hangi alanların değiştiğini bilir ve sadece onlar için UPDATE üretir.

### 7. Aralık çakışma formülü (Gün 6'nın provası)
İki zaman aralığı `[A, B)` ve `[C, D)` **çakışır** ⇔ `A < D  VE  C < B`
- 09–12 ile 11–13: 9 < 13 ve 11 < 12 → **çakışır**.
- 09–12 ile 12–14: 9 < 14 ama 12 < 12 değil → **çakışmaz** (biri bittiği anda diğeri başlıyor).
- Bugün çalışma saatlerinde kullandık. Gün 6'da randevularda aynı formülü kullanacağız (bitiş = başlangıç + hizmet süresi).

### 8. Kültür (Culture) ve ondalık sayılar
- `UseRequestLocalization` ile tr-TR sabitlendi:
  - Ekranda `₺1.250,75`, `Pazartesi` gibi Türkçe biçimler görünür.
  - Formdan gelen `750,50` doğru okunur.
- **Sorun**: Kültür sabitlenmeseydi İngilizce bir sunucuda `750,50` yanlış okunabilirdi (virgül binlik ayırıcı sanılırdı).
- **İstemci tarafı**: jQuery Validation varsayılan olarak noktalı sayı bekler. `_ValidationScriptsPartial` içinde `number` ve `range` kontrollerini virgülü kabul edecek şekilde değiştirdik.

### 9. Diğer
- **İç içe layout**: `_AdminLayout` → `Layout = "/Views/Shared/_Layout.cshtml"`. `@section Scripts` alt sayfadan ana layout'a aktarılır.
- **Partial form** (`_HizmetForm`, `_VeterinerForm`): Ekle ve Düzenle aynı alanları kullanıyor. Bir kez yazılır, iki yerde kullanılır (DRY: Don't Repeat Yourself).
- **ViewBag**: Controller'dan view'a hızlıca veri taşır ama tip güvenliği yoktur (Panel özetinde kullandık). Tip güvenli yol `@model`'dir.
- **`NotFound()` / `BadRequest()`**: 404 (kayıt yok) ve 400 (adresteki id ile formdaki id farklı) durum kodları.
- **Hekim silme**: Hekimin giriş hesabı da siliniyor. Aksi halde hekimi olmayan "Veteriner" rollü bir hesap ortada kalırdı.
- **Hesabı önce açmak**: Hekim eklerken giriş hesabı başarısız olursa (ör. e-posta zaten var) hekim kaydı da yapılmıyor. Böylece yarım veri oluşmuyor.

## Hocanın sorabileceği sorular
1. **Admin paneline normal bir üye girebilir mi? Nasıl engellediniz?**
   Giremez. Tüm admin controller'ları `AdminTemelController`'dan türüyor, onda da `[Authorize(Roles = Roller.Admin)]` var. Üye girmeye çalışırsa "Erişim Engellendi" sayfasına yönlendirilir. Menüdeki linki gizlemek ek bir kolaylık, asıl koruma bu etiket.
2. **Neden iş kurallarını controller'a değil de servise yazdınız?**
   Aynı kurallar MVC, REST API ve MCP'den çağrılacak. Kural tek yerde olursa tutarlı kalır. Controller sadece HTTP ile ilgilenir.
3. **Randevusu olan bir hizmeti silersem ne olur?**
   Servis önce `AnyAsync` ile kontrol ediyor ve "silinemez" mesajı döndürüyor. Bu kontrol atlansa bile veritabanındaki FK `Restrict` (NO ACTION) olduğu için silme yine engellenir. Yani iki katmanlı bir koruma var.
4. **Hekimin hizmetlerini güncellerken ne oluyor?**
   Çoka-çok ilişki. `Hizmetler` koleksiyonunu temizleyip seçilenleri ekliyorum. EF, `HizmetVeteriner` ara tablosunda gerekli DELETE ve INSERT komutlarını kendisi üretiyor.
5. **Çalışma saatinin çakıştığını nasıl anlıyorsunuz?**
   `yeniBaslangic < eskiBitis && eskiBaslangic < yeniBitis`. 12:00'de biten ve 12:00'de başlayan iki aralık çakışmaz.
6. **`[Bind]` ne işe yarar?**
   Formdan kabul edilecek alanları sınırlar. Böylece kullanıcı forma ek alan koyup değiştirmemesi gereken bir değeri değiştiremez (over-posting).
7. **Silme işlemi neden iki adımlı (onay sayfası + POST)?**
   Kullanıcı yanlışlıkla silmesin diye onay alınıyor. Silme veri değiştirdiği için de POST ve anti-forgery token ile yapılıyor.
8. **`AddScoped` ne demek?**
   Her HTTP isteği için servisin bir örneği oluşturulur ve istek bitince atılır. DbContext de Scoped olduğu için servisler de öyle.
9. **Ücreti "750,50" yazınca nasıl doğru kaydediliyor?**
   Uygulamanın kültürünü tr-TR'ye sabitledik. Model binding virgülü ondalık ayırıcı olarak okuyor. Tarayıcı tarafında da jQuery Validation'ı virgül kabul edecek şekilde ayarladık.

## Kendin dene
- [ ] Admin olarak gir (`b241200058@sakarya.edu.tr` / `sau`), **Admin Paneli → Hizmetler**'de yeni bir hizmet ekle, düzenle, sil.
- [ ] Hizmet eklerken ücrete `abc` yaz. Sayfa yenilenmeden hata çıkar (istemci tarafı doğrulama). F12 → Network'te istek gitmediğini gör.
- [ ] Yeni bir hekim ekle, giriş hesabı aç. Çalışma saatine Pazartesi 10:00–12:00 ekle, sonra 11:00–13:00 eklemeyi dene ve hatayı gör. Çıkış yap ve yeni hekim hesabıyla giriş yap.
- [ ] Üye hesabıyla gir (`uye@ornek.com` / `uye123`) ve adres çubuğuna `/Admin/Hizmet` yaz. Ne oluyor?
- [ ] Çıkış yapmışken `/Admin` adresine git. Adres çubuğundaki `ReturnUrl`'yi gör. Admin olarak giriş yapınca otomatik olarak admin paneline döndüğünü izle.
- [ ] SSMS'te bir hekimin hizmetlerini değiştirmeden önce ve sonra `SELECT * FROM HizmetVeteriner` çalıştır ve farkı gör.
- [ ] `Program.cs`'te `UseAuthentication()` satırını geçici olarak `UseAuthorization()`'ın altına taşı. Admin olarak `/Admin`'e girmeyi dene. Ne oluyor, neden? Sonra geri al.
