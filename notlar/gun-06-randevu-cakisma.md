# Gün 6 — Randevu Servisi: Müsaitlik ve Çakışma Kontrolü (2026-12-11)

## Bugün ne yaptık?
1. **`Services/RandevuService.cs`** projenin en önemli iş kurallarını içeriyor:
   - `UygunSaatlerAsync(hekim, hizmet, tarih)`: o gün boş olan başlangıç saatleri (15 dakikada bir).
   - `OlusturAsync(hayvan, hekim, hizmet, başlangıç, kullaniciId)`: 6 kuralı kontrol edip randevuyu "Bekliyor" olarak kaydeder.
   - `UyeRandevulariAsync(kullaniciId)`: üyenin bütün randevuları.
   - `IptalEtAsync(id, kullaniciId)`: üye kendi randevusunu iptal eder.
   - `HizmetiVerenHekimlerAsync(hizmet)`: seçilen hizmeti veren hekimler.
2. **Üye ekranları** (`RandevuController`):
   - `/Randevu/Al`: iki adımlı. Önce seçimler (GET formu), sonra boş saatlerden birini seçme (POST formu).
   - `/Randevu`: Randevularım listesi. Durum rozetleri ve İptal butonu burada.
3. **`RandevuDurumuMetinleri`**: enum'u ekranda Türkçe ve renkli göstermek için extension metodlar (`r.Durum.Metin()`).
4. **Menü ve butonlar:** menüye "📅 Randevularım" linki, hayvan detayına "Randevu al" butonu eklendi.
5. **`site.css`**: hata yokken boş kırmızı doğrulama kutusu görünmesin diye `.validation-summary-valid { display:none }` eklendi.

Onay/red, veteriner paneli ve muayene notu **Gün 7**'de.

**Test edilen 42 senaryo** (gelecek Pazartesi üzerinde):
- **Boş saat listesi:** 30 dakikalık hizmette son saat 16:30. 120 dakikalık hizmette son saat 15:00. Cumartesi için boş saat yok.
- **Çakışma matrisi:**

  | Yeni randevu (dolu: 10:00-10:30) | Sonuç |
  |---|---|
  | 10:00, 09:45, 10:15 | ret |
  | 120 dakikalık hizmet 09:00'da | ret |
  | 09:30 ve 10:30 (uç uca) | kabul |

- **Diğer kurallar:**
  - Aynı hayvan başka bir hekimde aynı saatte olamaz.
  - Çalışma saati sınırları: Zeynep Hanım 09-13 çalışıyor; 12:30 kabul ediliyor, 12:45 ve 08:30 reddediliyor.
  - Geçmiş zaman reddediliyor.
  - Hekimin vermediği hizmet reddediliyor.
  - Saat seçilmezse hata veriyor.
- **IDOR:** Başkasının hayvanı adına randevu alma denemesi 404. Başkasının randevusunu iptal etme denemesi 404. Bu denemelerden sonra hiçbir kaydın değişmediği SQL'de doğrulandı.
- **Snapshot:** Hizmet fiyatı 999 yapıldı, eski randevunun ücreti yine 750 kaldı.
- **İptal ve saatin boşalması:**
  - İptal edilen veya reddedilen randevunun saati yeniden alınabiliyor.
  - Onaylanmış randevu saati dolu tutuyor.
  - İptal edilmiş ya da zamanı geçmiş randevu iptal edilemiyor.

## Kavramlar

### 1. Aralık çakışma formülü (sunumun yıldızı)
İki zaman aralığı **[A, B)** ve **[C, D)** ancak şu durumda çakışır:
```
A < D   VE   C < B
```
Kodda (`RandevuService.CakisiyorMu`):
```csharp
mevcutRandevular.Any(r => bas < r.BitisZamani && r.BaslangicZamani < bit);
```
- **Neden bu kadar kısa?** Çakışmanın bütün halleri (soldan taşma, sağdan taşma, içinde kalma, dışını kapsama) bu iki şartla yakalanır.
  Tersinden düşünmek kolay: iki aralık ancak biri diğeri **başlamadan önce bitiyorsa** çakışmaz (`B <= C` veya `D <= A`). Formül bunun tersidir.
- **Neden `<` ve `<=` değil?** Uç uca randevular çakışmasın diye: 10:00-10:30'dan sonra 10:30-11:00 alınabilir. `[A, B)` gösterimindeki yarı açık parantez "B dahil değil" demektir.
- Aynı formülü **Gün 4**'te hekimin çalışma saatlerinin çakışmasında da kullandık.

### 2. Hizmet süresi dahil bitiş
Randevunun bitişi = başlangıç + **hizmetin süresi**. 09:00'da başlayan 120 dakikalık bir kısırlaştırma 11:00'e kadar sürer. Bu yüzden 10:00'daki randevuyla çakışır.
- Saat listesinde son başlangıç saati de süreye göre değişir: 17:00'de biten hekimde 30 dakikalık hizmetin son saati 16:30, 120 dakikalık hizmetinki 15:00.

### 3. Randevunun alınabilmesi için 6 şart (`OlusturAsync`)
| # | Kural | Hata mesajı |
|---|---|---|
| 1 | Hayvan bu kullanıcının mı? (IDOR) | 404 |
| 2 | Hekim bu hizmeti veriyor mu? (çoka-çok) | "bu hizmeti vermiyor" |
| 3 | Gelecekte mi, aynı gün içinde bitiyor mu? | "Geçmiş bir zamana..." |
| 4 | Hekimin o günkü çalışma aralığının **tamamen** içinde mi? | "Hekim bu saatte çalışmıyor" |
| 5 | Hekimin aktif bir randevusuyla çakışıyor mu? | "başka bir randevusu var" |
| 6 | Aynı hayvanın aktif bir randevusuyla çakışıyor mu? | "Pamuk için bu saatte..." |

**Aktif = Bekliyor veya Onaylandı.** Reddedilen, iptal edilen ve tamamlanan randevular saati meşgul etmez.

### 4. Sayfadaki listeye güvenme, POST'ta yeniden kontrol et
Saat listesi sayfada gösteriliyor, ama POST geldiğinde servis **bütün kuralları baştan** kontrol ediyor. Sebepleri:
- Kullanıcı listede olmayan bir saati elle gönderebilir (F12 ya da Postman ile).
- Sayfayı açtığı ile gönderdiği an arasında başka biri aynı saati almış olabilir.

Hem liste hem kayıt **aynı yardımcı metodları** (`CalismaSaatiIcindeMi`, `CakisiyorMu`) kullanıyor. Bu yüzden "listede vardı ama kaydedemedim" tutarsızlığı oluşmaz.

### 5. Snapshot (anlık kopya)
Randevu oluşturulurken hizmetin **o anki** süresi ve ücreti randevuya kopyalanır (`SureDakika`, `Ucret`). Admin ertesi gün fiyatı değiştirse bile:
- eski randevuların ücreti değişmez (fatura ve ciro raporu doğru kalır),
- eski randevunun süresi değişmez (çakışma hesabı bozulmaz).

Testte fiyatı 750'den 999'a çektik; randevu 750 olarak kaldı.

### 6. Durum makinesi (state machine)
```
Bekliyor ──onay──> Onaylandı ──muayene──> Tamamlandı
   │                  │
   ├──red──> Reddedildi
   └──────────┴──iptal (üye)──> İptalEdildi
```
- Her geçiş sadece **belirli bir durumdan** yapılabilir. Örneğin iptal edilmiş bir randevu tekrar iptal edilemez, tamamlanmış bir randevu reddedilemez.
- Bugün yazılan geçişler: "oluştur → Bekliyor" ve "Bekliyor/Onaylandı → İptalEdildi". Onay, red ve tamamlama Gün 7'de.
- **İptal = silme değil**: kayıt durumu değişerek kalır, geçmiş görülebilir.

### 7. Çakışmayı neden SQL'de değil bellekte (C#) kontrol ediyoruz?
`Randevu.BitisZamani` C#'ta hesaplanan bir özellik (`=> BaslangicZamani.AddMinutes(SureDakika)`); veritabanında böyle bir sütun yok. EF bu özelliği SQL'e çeviremez ve hata verir.
- **Çözüm:** O hekimin **o günkü** aktif randevularını tek sorguyla çekiyoruz (birkaç satır), çakışmayı C#'ta hesaplıyoruz. Basit ve yeterince hızlı.
- Gün 2'de eklediğimiz `(VeterinerId, BaslangicZamani)` indeksi tam bu sorguyu hızlandırıyor.

### 8. GET formu ve POST formu
- **1. adım `method="get"`:** hiçbir şey kaydetmiyor, sadece arama yapıyor. Seçimler adres çubuğunda görünür (`?HizmetId=1&VeterinerId=1&Tarih=...`), sayfa yenilenebilir. Anti-forgery token gerekmez.
- **2. adım `method="post"` + `[ValidateAntiForgeryToken]`:** veri değiştiriyor (randevu oluşturuyor).
- **Kural:** Veriyi değiştiren her işlem POST olur; okuma ve arama GET olur.

### 9. Küçük ama sorulabilecek şeyler
- **`ModelState.Clear()` (GET'te):**
  - Tag helper'lar kutunun değerini önce ModelState'ten okur.
  - Controller hekim seçimini sıfırlasa bile ModelState'teki eski değer ekranda görünürdü. Bu yüzden ModelState temizleniyor.
- **Extension method:** `public static string Metin(this RandevuDurumu durum)` sayesinde enum'a dokunmadan `r.Durum.Metin()` yazılabiliyor.
- **`switch` ifadesi:** `durum switch { Bekliyor => "...", ... }` uzun `if-else` zincirinin kısa yazımıdır.
- **Tuple dönüşü:** `(IslemSonucu Sonuc, int RandevuId)` metodun iki değer döndürmesini sağlar.
- **`Expression<Func<Randevu,bool>>`:** `GunlukAktifRandevularAsync` metoduna verilen şart (hekime göre ya da hayvana göre). Bu şart C#'ta çalıştırılmaz, EF onu SQL'deki WHERE'e çevirir.
- **jQuery Validation `ignore`:** Saat düğmeleri (`btn-check`) aslında gizli radio butonları. jQuery Validation gizli alanları kontrol etmez; "saat seçin" uyarısı çıksın diye `settings.ignore = ''` yapıldı.

### 10. Bilinen sınır: aynı anda iki istek (race condition)
İki kişi **aynı milisaniyede** aynı saate randevu isterse, iki istek de "boş mu?" kontrolünü geçip ikisi de kaydedebilir. Kontrol ile kayıt arasında çok kısa bir boşluk var.
- **Gerçek sistemde çözümler:**
  - Veritabanı işlemini (transaction) `Serializable` izolasyonla açmak.
  - Ya da hekim ve saat üzerine kilit veya benzersiz kısıt koymak.
- Ödev ölçeğinde (tek klinik, az kullanıcı) bu ihtimal çok düşük. Bilerek basit tuttuk, ama sorulursa bilmek önemli.

## Hocanın sorabileceği sorular
1. **"Çakışmayı nasıl kontrol ediyorsun?"**
   `yeniBaşlangıç < eskiBitiş VE eskiBaşlangıç < yeniBitiş`. Bitişe hizmet süresi dahil. Sadece Bekliyor ve Onaylandı randevular hesaba katılıyor.
2. **"10:00-10:30 randevusu varken 10:30'a randevu alınabilir mi?"**
   Evet. Formülde `<` kullanıldığı için uç uca randevular çakışmaz.
3. **"09:00'da 2 saatlik ameliyat, 10:00'da muayene olabilir mi?"**
   Hayır. Ameliyatın bitişi 11:00. 09:00 < 10:30 ve 10:00 < 11:00, yani çakışıyor.
4. **"Hekimin çalışma saati dışında randevu alınabilir mi?"**
   Hayır. Randevunun hem başlangıcı hem **bitişi** (süre dahil) hekimin o günkü aralıklarından birinin içinde olmalı. Zeynep Hanım 13:00'te bitiriyor; 12:45'te başlayan 30 dakikalık randevu 13:15'te biteceği için reddediliyor.
5. **"Hizmetin fiyatı değişirse eski randevular ne olur?"**
   Değişmez. Randevu oluşturulurken süre ve ücret randevuya kopyalanıyor (snapshot).
6. **"Saat listesinde olmayan bir saati elle gönderirsem?"**
   Servis POST'ta bütün kuralları yeniden kontrol ediyor. Listeye güvenilmez.
7. **"Reddedilen randevunun saati ne olur?"**
   Boşalır. Çakışma kontrolü sadece Bekliyor ve Onaylandı randevulara bakıyor.
8. **"Başkasının hayvanı için randevu alabilir miyim?"**
   Hayır. Servis hayvanın `SahipId`'sini giriş yapan kullanıcıyla karşılaştırıyor, değilse 404 dönüyor.
9. **"Neden randevu iptalinde kaydı silmiyorsun?"**
   Geçmiş korunsun diye. Durum İptalEdildi oluyor ve saat boşalıyor.
10. **"İki kişi aynı anda aynı saate basarsa?"**
    Teorik olarak ikisi de kaydedilebilir (race condition). Çözümü transaction ve kilit ya da benzersiz kısıt. Ödev ölçeğinde bilerek basit tuttuk.
11. **"Bu kuralları neden controller'a yazmadın?"**
    Gün 8'deki REST API ve Gün 9'daki MCP aracı (`uygun_saatler`, `randevu_olustur`) da aynı kuralları kullanacak. Kurallar tek yerde, serviste.

## Kendin dene
1. `uye@ornek.com` ile gir. Pamuk için gelecek Pazartesi Dr. Ayşe Yılmaz'dan 10:00 Genel Muayene al.
2. Aynı gün Kısırlaştırma (120 dk) için saatlere bak: 08:00'den 11:00'e kadar hangi saatler kayboldu, neden?
3. SSMS'te randevuyu bul ve `Durum` alanını `2` (Reddedildi) yap. Saat listesini yenile: 10:00 geri geldi mi?
4. SSMS'te `UPDATE Hizmetler SET Ucret = 999 WHERE Id = 1` çalıştır, Randevularım'a bak: ücret değişti mi? Sonra 750'ye geri al.
5. `CakisiyorMu` içindeki `<` işaretlerini **geçici olarak** `<=` yap. 10:30 artık alınamıyor mu? Sonra `git restore .` ile geri al.
6. Kâğıda iki aralık çiz: [09:00, 11:00) ve [10:00, 10:30). Formülü adım adım uygula.
7. SSMS'te bir hekimin bir günlük randevularını listele:
   ```sql
   SELECT BaslangicZamani, DATEADD(minute, SureDakika, BaslangicZamani) AS Bitis, Durum
   FROM Randevular WHERE VeterinerId = 1 ORDER BY BaslangicZamani;
   ```
