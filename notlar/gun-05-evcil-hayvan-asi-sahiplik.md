# Gün 5 — Evcil Hayvan + Aşı Kaydı CRUD, Sahiplik Kontrolü (IDOR) (2026-12-08)

## Bugün ne yaptık?
1. **Servisler:** `EvcilHayvanService` ve `AsiKaydiService`.
   - Her metod `kullaniciId` alır. Her sorguda sahiplik şartı vardır.
2. **`IslemSonucu`'na `KayitYok` eklendi:** "bulunamadı / senin değil" hatası (404) ile "kural ihlali" hatası (formda mesaj) birbirinden ayrıldı. Gün 8'deki API de bu ayrımı kullanacak (404 / 400).
3. **`UyeTemelController`:** `[Authorize(Roles = "Uye")]` ve `KullaniciId` özelliği (giriş çerezindeki claim'den okunur).
4. **Controller'lar:**
   - `EvcilHayvanController`: Index, Detay, Ekle, Duzenle, Sil.
   - `AsiKaydiController`: Ekle, Duzenle, Sil. Aşılar hayvanın Detay sayfasında listelenir.
5. **ViewModel'ler:** `EvcilHayvanFormViewModel` (fotoğraf dosyası dahil) ve `AsiKaydiFormViewModel`.
6. **Fotoğraf yükleme:**
   - `IFormFile` ve `enctype="multipart/form-data"` ile.
   - Dosya `wwwroot/uploads/hayvanlar/<guid>.jpg` olarak kaydedilir.
   - Kurallar: JPG/PNG/WEBP, en fazla 2 MB.
   - Fotoğraf değişince eskisi silinir, hayvan silinince fotoğrafı da silinir.
   - `uploads/` klasörü `.gitignore`'da.
7. **`Program.cs`:**
   - İki yeni servis kaydı.
   - `app.UseStaticFiles()`, çünkü çalışma sırasında yüklenen dosyaları `MapStaticAssets` sunmaz.
8. **Menü ve ana sayfa:** Menüde sadece Üye'nin gördüğü "🐾 Hayvanlarım" linki var. Ana sayfaya Üye ol / Giriş yap / Hayvanlarıma git butonları eklendi.
9. **`EvcilHayvan.YasMetni()`:** yaşı doğum tarihinden hesaplar ("2 yaşında", "5 aylık").

**Test edilen 46 senaryo:**
- **Rol kontrolü:** girişsiz kullanıcı giriş sayfasına, Admin ve Veteriner "Erişim engellendi" sayfasına yönlenir.
- **İki üyeyle IDOR denemeleri:**
  - Ali, B'nin hayvanına ve aşısına ait 6 sayfaya GET isteği attı → hepsi 404.
  - Aynı kayıtlar için 5 değiştirme isteği (POST) attı → hepsi 404.
  - Gizli `EvcilHayvanId` alanını değiştirerek başkasının hayvanına aşı eklemeyi denedi → 404.
  - Kendi aşısını başka hayvana "taşımayı" denedi → taşınmadı.
  - Sonuçlar SQL'de de doğrulandı.
- **Over-posting:** formdan gönderilen `SahipId` yok sayıldı.
- **Fotoğraf:** yükleme ve sunma çalıştı; .txt dosyası ve 3 MB'lık dosya reddedildi.
- **Tarih kuralları:** gelecek doğum tarihi reddedildi; sonraki doz, yapıldığı tarihten önce olamıyor.
- **Diğer:** virgüllü kilo (`12,5`) doğru kaydedildi. Düzenleme formu tarih ve kiloyu dolu getiriyor. Randevusu olan hayvan silinemiyor. Fotoğraf değişince veya hayvan silinince eski dosya diskten siliniyor.

## Üye sayfaları
| Adres | Ne yapar |
|---|---|
| `/EvcilHayvan` | Hayvanlarım (kartlar: foto, tür, yaş, kilo, sonraki aşı) |
| `/EvcilHayvan/Detay/1` | Hayvan bilgileri + aşı tablosu ("Gecikti" / "Yaklaşıyor" rozetleri) |
| `/EvcilHayvan/Ekle`, `/Duzenle/1`, `/Sil/1` | Hayvan CRUD |
| `/AsiKaydi/Ekle?hayvanId=1` | O hayvana aşı ekle |
| `/AsiKaydi/Duzenle/5`, `/AsiKaydi/Sil/5` | Aşı düzenle / sil |

Deneme: `uye@ornek.com` / `uye123` ile gir. Kendi hayvanının id'sini adres çubuğunda başka bir sayıyla değiştir → 404.

## Kavramlar

### 1. IDOR (Insecure Direct Object Reference) — bugünün en önemli konusu
**Benzetme:** Otelde oda kartın 205'i açıyor. Kartın üstündeki numarayı kalemle 206 yapsan 206 açılmamalı. Kapı kartın **gerçekten** kime verildiğini kontrol eder, üstünde yazan numaraya bakmaz.

**Saldırı:** Ali `/EvcilHayvan/Detay/1` adresinde kendi kedisini görüyor. Adresi `/EvcilHayvan/Detay/2` yaparsa ne olur? Sahiplik kontrolü olmasaydı başkasının köpeğini, aşılarını ve fotoğrafını görür, hatta silebilirdi.

**Çözüm (bizim kodumuz):**
```csharp
// EvcilHayvanService.GetirAsync
_db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id && h.SahipId == kullaniciId);
```
- Sadece `h.Id == id` deseydik açık olurdu. `&& h.SahipId == kullaniciId` şartı başkasının kaydını **sorgudan hiç döndürmez**.
- Aşı tablosunda sahip sütunu yok. Sahiplik **hayvan üzerinden** kontrol edilir: `a.EvcilHayvan.SahipId == kullaniciId`. EF bunu SQL'de JOIN'e çevirir.
- Kontrol **her işlemde** yapılır: liste, detay, düzenleme formu (GET), düzenleme kaydı (POST), silme onayı, silme.
  - Sadece GET'i korumak yetmez. Saldırgan formu hiç açmadan doğrudan POST atabilir; testte bunu denedik.

### 2. Kullanıcı kimliği NEREDEN alınır? (claim)
```csharp
protected string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
```
- Giriş yapınca Identity, kullanıcının Id'sini bir **claim** (kimlik bilgisi) olarak çereze yazar.
- Çerez sunucunun gizli anahtarıyla **şifreli ve imzalıdır**. Kullanıcı değiştirirse imza bozulur ve çerez geçersiz olur.
- **Kural:** Kimlik bilgisi formdan, adresten (`?userId=`) veya gizli alandan ASLA alınmaz. Bunların hepsi kullanıcının elindedir.
- Gün 9'da MCP'de de aynı kural geçerli: kimlik token'dan alınır, araç parametresi olarak alınmaz.

### 3. Neden 403 değil de 404?
- 403 (Forbidden) "bu kayıt var ama senin değil" demektir. Saldırgan id'leri tek tek deneyerek hangi kayıtların var olduğunu öğrenir (bilgi sızıntısı).
- 404 (Not Found): "yok" der. Saldırgan, kaydın gerçekten olmadığını mı yoksa başkasına ait olduğunu mu bilemez.
- Bizim serviste ikisi zaten aynı sorgudan çıkıyor (`null`), bu yüzden ayırt etmek mümkün bile değil.

### 4. Gizli alan (hidden input) güvenilmezdir
Aşı formunda `<input type="hidden" name="EvcilHayvanId" value="1">` var. Kullanıcı tarayıcının geliştirici araçlarıyla (F12) bunu 2 yapabilir.
- **Ekle:** Servis `AnyAsync(h => h.Id == asi.EvcilHayvanId && h.SahipId == kullaniciId)` ile "bu hayvan senin mi?" diye sorar.
- **Düzenle:** Aşının hayvanı hiç değiştirilmez. `EvcilHayvanId` kopyalanmaz, sadece ad ve tarihler güncellenir.

### 5. Over-posting'e karşı ViewModel (tekrar, ama bu sefer neden ŞART?)
- `EvcilHayvan` entity'sinde `SahipId` var. Formu entity'ye bağlasaydık biri forma `SahipId=...` ekleyerek hayvanı başkasının üzerine yazabilirdi.
- ViewModel'de `SahipId` alanı **yok**, bu yüzden formdan gelse bile bağlanacak bir yer bulamaz. Testte `SahipId` gönderdik ve yok sayıldı.
- Ayrıca entity'nin `Sahip` navigation property'si zorunlu (null olamaz). Entity'yi doğrudan bağlasaydık `ModelState` "Sahip alanı zorunlu" diye hata verirdi.
- **Nullable + [Required]:** `DateOnly? DogumTarihi`. Yeni formda kutu boş gelir (yoksa `01.01.0001` yazardı), `[Required]` da boş bırakılmasını engeller.

### 6. Dosya yükleme (IFormFile, multipart)
- Form `enctype="multipart/form-data"` olmalı. Olmazsa tarayıcı sadece dosya **adını** gönderir ve `Fotograf` null gelir.
- `IFormFile`: `FileName`, `Length` (bayt), `ContentType` (`image/png`), `CopyToAsync(stream)`.
- **Güvenlik kuralları (EvcilHayvanService):**
  - Uzantı beyaz listesi (`.jpg .jpeg .png .webp`) ve `ContentType` `image/` ile başlamalı.
  - Boyut sınırı: 2 MB. Diskin doldurulmasını engeller.
  - Dosya adı **Guid** olur. Kullanıcının dosya adı (`../../Program.cs`, `kedi.jpg`) kullanılmaz; böylece hem "path traversal" hem de iki kişinin aynı adlı dosyasının çakışması engellenir.
  - Silerken sadece `/uploads/hayvanlar/` altındaki dosyalara dokunulur.
- **Veritabanında dosyanın kendisi değil, sadece yolu saklanır** (`/uploads/hayvanlar/ab12....png`). Veritabanı küçük kalır, dosyayı tarayıcı doğrudan indirir.
- Sıra önemli: önce `SaveChanges`, **sonra** eski dosyayı sil. Kayıt hata verirse fotoğraf kaybolmaz.
- **`MapStaticAssets` ve `UseStaticFiles` farkı:**
  - `MapStaticAssets` derleme anında wwwroot'taki dosyaların listesini çıkarır ve sadece onları sunar (sıkıştırma, önbellek).
  - Çalışma sırasında yüklenen dosyalar o listede yok; onlar için `UseStaticFiles` gerekir.
- Bilinen sınır: `wwwroot`'taki fotoğrafı, adresini bilen herkes açabilir. Ancak adres tahmin edilemez bir Guid olduğu için pratikte bulunamaz. Daha sıkı bir sistemde dosyalar wwwroot dışında tutulur ve bir controller action'ı sahiplik kontrolü yaparak sunar.

### 7. İş kuralları (servis içinde)
| Kural | Nerede |
|---|---|
| Doğum tarihi gelecekte olamaz / 50 yıldan eski olamaz | `EvcilHayvanService.BilgileriKontrolEt` |
| Aşı tarihi gelecekte olamaz; sonraki doz > yapıldığı tarih | `AsiKaydiService.TarihleriKontrolEt` |
| Randevusu olan hayvan silinemez | `EvcilHayvanService.SilAsync` |

**Randevusu olan hayvan neden silinemez?** Veritabanında `Randevu → EvcilHayvan` ilişkisi **Cascade**. Hayvan silinseydi geçmiş randevuları ve muayene notları **sessizce** silinirdi. Aşı kayıtlarının hayvanla birlikte silinmesi (cascade) ise sorun değil: hayvansız aşı kaydının anlamı yok.

İstemci tarafında da yardım var: tarih kutusunda `max="bugün"`, dosya seçicide `accept=".jpg,..."`. Ama bunlar sadece kolaylık. JavaScript kapatılabilir veya istek elle gönderilebilir; asıl kontrol sunucuda.

### 8. Küçük ama sorulabilecek şeyler
- **`IslemSonucu.Bulunamadi(...)` / `KayitYok`:** Controller, hata mesajının metnini karşılaştırmak yerine (`if (Hata == "...")`, kırılgan) bu bayrağa bakar.
- **`YasMetni()` neden metod?** Yaş her gün değişir, saklanmaz, doğum tarihinden hesaplanır. EF metodları sütuna çevirmez.
- **`<datalist>`:** aşı adı yazarken öneri listesi çıkar, ama listede olmayan bir ad da yazılabilir.
- **`SelectList`:** tür dizisini `<select>` seçeneklerine çevirir.
- **`ToString("d")`:** kısa tarih biçimi; tr-TR'de `08.12.2026`.
- **`type="date"` kutusu:** değeri her dilde `yyyy-MM-dd` olarak gönderir. Sunucu da `DateOnly`'yi bu biçimden okur.

## Hocanın sorabileceği sorular
1. **"Ben adres çubuğunda id'yi değiştirirsem başkasının hayvanını görebilir miyim?"**
   Hayır. Servisteki her sorguda `SahipId == girişYapanKullanıcı` şartı var. Başkasının kaydı sorgudan dönmez, controller 404 verir. *(Canlı göster: `/EvcilHayvan/Detay/1` → 2 yap.)*
2. **"Giriş yapan kullanıcının id'sini nereden alıyorsun? Formdan gelse olmaz mı?"**
   Giriş çerezindeki `NameIdentifier` claim'inden alıyorum. Çerez sunucu tarafından şifrelenip imzalanıyor, kullanıcı değiştiremez. Form, adres ve gizli alanlar kullanıcının elinde olduğu için güvenilmez.
3. **"Neden 403 değil 404 dönüyorsun?"**
   403, kaydın var olduğunu ele verir. 404 ile saldırgan hiçbir şey öğrenemez. Ayrıca "yok" ile "senin değil" bizim sorgumuzda zaten aynı sonucu veriyor.
4. **"Aşı formundaki gizli `EvcilHayvanId`'yi değiştirirsem?"**
   Eklemede servis hayvanın bana ait olup olmadığını kontrol eder, değilse 404 döner. Düzenlemede ise hayvan id'si hiç güncellenmez.
5. **"Sadece Detay sayfasını korumak yetmez mi?"**
   Yetmez. Saldırgan formu açmadan doğrudan POST isteği gönderebilir. Bu yüzden Duzenle ve Sil'in hem GET hem POST'unda, kontrol de serviste yapılıyor.
6. **"Fotoğrafı veritabanına mı kaydediyorsun?"**
   Hayır. Dosya diske (wwwroot/uploads) kaydediliyor, veritabanında sadece yolu tutuluyor. Dosya adı Guid; uzantı ve boyut kontrol ediliyor.
7. **"Kullanıcının yüklediği dosyanın adını neden kullanmıyorsun?"**
   `../` içeren adlarla başka klasöre yazılabilir (path traversal). İki kişi aynı adla yüklerse dosyalar birbirinin üzerine yazılır.
8. **"Formda `enctype` neden var?"**
   Dosya içeriğini gönderebilmek için `multipart/form-data` şart. Varsayılan biçim sadece metin alanlarını taşır.
9. **"Hayvanı silince aşıları ne oluyor? Randevuları?"**
   Aşılar cascade ile birlikte silinir. Randevusu olan hayvanı ise servis silmeye izin vermiyor, çünkü cascade randevu geçmişini de silerdi.
10. **"Admin başka bir üyenin hayvanını görebiliyor mu?"**
    Şu an hayvan sayfaları sadece Üye rolüne açık. Admin sadece panelde toplam sayıyı görüyor. Gün 7'de veteriner, randevusu olduğu hayvanların bilgisini görecek.

## Kendin dene
1. `uye@ornek.com` ile gir, Pamuk'un adresindeki id'yi `999` yap → 404.
2. Kendine yeni bir üye hesabı aç (`/Hesap/Kayit`), bir hayvan ekle. Diğer hesapla o hayvanın id'sini dene.
3. Aşı ekleme formunda F12 → Elements → gizli `EvcilHayvanId` değerini diğer hesabın hayvanının id'siyle değiştirip gönder → 404.
4. `EvcilHayvanService.GetirAsync` içindeki `&& h.SahipId == kullaniciId` kısmını **geçici olarak** sil, 2. adımı tekrar dene. Açığı gör, sonra `git restore .` ile geri al.
5. Ekle formunda `enctype` satırını sil, fotoğraflı hayvan ekle. Fotoğraf kaydedilmez. Neden?
6. SSMS'te `SELECT Ad, SahipId, FotografYolu FROM EvcilHayvanlar` sorgusunu çalıştır. Fotoğraf dosyasını `VeterinerKlinik/wwwroot/uploads/hayvanlar` klasöründe bul.
7. SSMS'te bir aşının sahibini bulan sorguyu yaz (JOIN):
   ```sql
   SELECT a.AsiAdi, h.Ad AS Hayvan, u.Email AS Sahip
   FROM AsiKayitlari a
   JOIN EvcilHayvanlar h ON h.Id = a.EvcilHayvanId
   JOIN AspNetUsers u ON u.Id = h.SahipId;
   ```
