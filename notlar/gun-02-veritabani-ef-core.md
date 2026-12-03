# Gün 2 — Veritabanı, Entity Framework Core (2026-12-02)

## Bugün ne yaptık?
1. NuGet paketleri ekledik: `EntityFrameworkCore.SqlServer`, `EntityFrameworkCore.Tools`, `Identity.EntityFrameworkCore` (hepsi 10.0.15).
2. `dotnet-ef` aracını **yerel araç** olarak kurduk (`dotnet-tools.json`). Projeyi klonlayan biri `dotnet tool restore` ile aynı sürümü kurar.
3. `Models/` içine 8 entity sınıfı yazdık (aşağıda).
4. `Data/UygulamaDbContext.cs`: tablolar, ilişkiler, silme davranışları, indeks ve seed verisi.
5. `appsettings.json`'a bağlantı dizesi, `Program.cs`'e `AddDbContext` ekledik.
6. `dotnet ef migrations add IlkKurulum` → `dotnet ef database update` ile **VeterinerKlinikDb** veritabanı oluştu.

## Veritabanı modeli (ER diyagramı)
GitHub bu diyagramı otomatik çizer. Gün 10'da README raporuna da koyacağız.

```mermaid
erDiagram
    AspNetUsers ||--o{ EvcilHayvanlar : "sahibidir"
    AspNetUsers |o--o| Veterinerler : "hesabıdır"
    EvcilHayvanlar ||--o{ AsiKayitlari : "aşıları"
    EvcilHayvanlar ||--o{ Randevular : "randevuları"
    Veterinerler ||--o{ Randevular : "randevuları"
    Hizmetler ||--o{ Randevular : "hangi hizmet"
    Veterinerler ||--o{ Musaitlikler : "çalışma saatleri"
    Veterinerler }o--o{ Hizmetler : "HizmetVeteriner (ara tablo)"

    AspNetUsers {
        string Id PK
        string AdSoyad
        string Email
        string PasswordHash
    }
    Veterinerler {
        int Id PK
        string AdSoyad
        string Uzmanlik
        string KullaniciId FK
    }
    Hizmetler {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
    }
    Musaitlikler {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    EvcilHayvanlar {
        int Id PK
        string Ad
        string Tur
        date DogumTarihi
        decimal Kilo
        string SahipId FK
    }
    AsiKayitlari {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }
    Randevular {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicZamani
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
    Klinikler {
        int Id PK
        string Ad
        time AcilisSaati
        time KapanisSaati
    }
```

Diyagramı okuma: `||--o{` "bire-çok" demek. Bir kullanıcının **sıfır veya çok** hayvanı olur, her hayvanın **tam bir** sahibi vardır.

## Kavramlar

### 1. İlişkisel veritabanı: tablo, Primary Key, Foreign Key
- **Tablo**: Excel sayfası gibi. Satırlar kayıtlar, sütunlar alanlardır.
- **Primary Key (PK)**: Satırın kimlik numarasıdır, benzersizdir. Bizde `Id`. EF, `Id` adlı int alanı otomatik PK ve otomatik artan (IDENTITY) yapar.
- **Foreign Key (FK)**: Başka tablodaki bir satırı gösteren alan. `EvcilHayvan.SahipId` → `AspNetUsers.Id`. Veritabanı, var olmayan bir kullanıcıya hayvan bağlanmasına izin vermez (bütünlük).

### 2. İlişki türleri
| Tür | Örnek | Nasıl kurulur |
|---|---|---|
| Bire-çok (1-N) | Bir sahip, çok hayvan | Çok tarafına FK konur (`EvcilHayvan.SahipId`) |
| Çoka-çok (N-N) | Hekim ↔ Hizmet | **Ara tablo** gerekir: `HizmetVeteriner (VeterinerlerId, HizmetlerId)`. Biz iki tarafa da `ICollection` yazdık, EF ara tabloyu kendisi oluşturdu. |
| Bire-bir (1-1) | Kullanıcı ↔ Veteriner | FK + **unique index** (bir hesap tek hekime bağlanabilir) |

### 3. ORM ve Entity Framework Core
**ORM** (Object-Relational Mapper), C# nesneleri ile veritabanı tabloları arasında çevirmenlik yapar.
- SQL yazmadan `context.Hizmetler.Where(h => h.Ucret < 1000).ToList()` yazarız, EF bunu `SELECT ... WHERE Ucret < 1000` sorgusuna çevirir.
- Neden? Tip güvenliği sağlar (alan adını yanlış yazarsan derleme hatası alırsın), SQL injection'a karşı otomatik parametre kullanır, veritabanı değişse bile kod büyük ölçüde aynı kalır.

### 4. Code First ve Migration
- **Code First**: Önce C# sınıflarını yazarız, veritabanını EF bunlardan üretir. Tersi **Database First** olurdu (önce SSMS'te tablo çizilir, sınıflar ondan üretilir).
- **Migration**: Veritabanı şemasının **versiyon kontrolü**. Her migration "şu tabloyu ekle, şu sütunu değiştir" talimatlarıdır (`Data/Migrations/..._IlkKurulum.cs` içindeki `Up()` ve `Down()` metodlarına bak).
  - `dotnet ef migrations add Ad` → modeldeki değişikliği bulur ve migration dosyası **yazar** (veritabanına dokunmaz).
  - `dotnet ef database update` → henüz uygulanmamış migration'ları veritabanında **çalıştırır**.
  - Hangilerinin uygulandığı `__EFMigrationsHistory` tablosunda tutulur.
  - `ModelSnapshot.cs` dosyası modelin son halidir. EF yeni migration'da farkı buna bakarak bulur.

### 5. DbContext ve DbSet
- `DbContext` veritabanı oturumudur. Sorguları SQL'e çevirir, değişiklikleri takip eder, `SaveChanges()` ile kaydeder.
- `DbSet<Hizmet> Hizmetler` = `Hizmetler` tablosu.
- `IdentityDbContext<Kullanici>`'dan kalıtım aldığımız için Identity tabloları (`AspNetUsers`, `AspNetRoles`...) da aynı veritabanında oluştu.
- **Navigation property**: `randevu.Veteriner.AdSoyad` gibi ilişkili nesneye kodla gitmemizi sağlar. Veritabanında sütun değildir, FK sütunu (`VeterinerId`) üzerinden doldurulur.

### 6. Silme davranışları (OnDelete)
| Durum | Davranış | Neden |
|---|---|---|
| Hayvan silinir → aşıları, randevuları | **Cascade** (onlar da silinir) | Sahipsiz aşı kaydının anlamı yok |
| Randevusu olan hekim/hizmet silinmek istenir | **Restrict** (silinemez, hata) | Geçmiş randevular ve ciro raporu bozulmasın |
| Hekimin kullanıcı hesabı silinir | **SetNull** (`KullaniciId` NULL olur) | Hekim kaydı ve geçmişi kalsın |

SQL Server'da Restrict, `NO_ACTION` olarak görünür. İkisi de aynı işi yapar: "bağlı kayıt varken silme".

### 7. Diğer önemli detaylar
- **decimal ve double**: Para için `decimal` kullanılır. `double` ikilik tabanda saklandığı için 0.1 + 0.2 = 0.30000000000000004 gibi yuvarlama hataları çıkar. `[Precision(10,2)]` SQL'de `decimal(10,2)` sütunu üretir.
- **`string?` (nullable)**: Soru işareti "boş bırakılabilir" demek, veritabanında `NULL` izinli sütun olur. Soru işareti yoksa `NOT NULL` olur.
- **DateOnly / TimeOnly**: Doğum tarihinin saati, çalışma saatinin tarihi yoktur. SQL'de `date` ve `time` tiplerine dönüşürler.
- **enum (RandevuDurumu)**: Veritabanında sayı olarak saklanır (0 = Bekliyor). Kodda `RandevuDurumu.Onaylandi` yazarız ve yazım hatası yapma ihtimalimiz kalmaz.
- **Snapshot (Randevu.Ucret)**: Hizmetin fiyatı değişse bile eski randevu kendi fiyatını korur.
- **İndeks**: `(VeterinerId, BaslangicZamani)` indeksi, "bu hekimin bu günkü randevuları" sorgusunu hızlandırır. Kitabın arkasındaki dizin gibi düşün.
- **Seed (HasData)**: Başlangıç verisi migration'ın içine gömülür. Id'leri elle veririz, çünkü EF aynı satırı her seferinde tanıyabilmeli.
- **Bağlantı dizesi**: `Server=(localdb)\MSSQLLocalDB;Database=VeterinerKlinikDb;Trusted_Connection=True`
  - `Trusted_Connection=True` → Windows hesabınla giriş yapılır, **parola yok**. Bu yüzden `appsettings.json`'da durması güvenlidir. Parolalı bir sunucu olsaydı `dotnet user-secrets` kullanırdık.

## 🛠 SSMS ile veritabanını inceleme (adım adım)
> ⚠️ **Dikkat:** Bu bilgisayarda İKİ ayrı SQL Server var. Tam sürüm (`localhost` / `YUSUF`) Windows servisi olarak
> sürekli çalışıyor, veri bilimi dersinin veritabanları orada. **LocalDB** (`(localdb)\MSSQLLocalDB`) ise geliştirme için
> hafif bir sürüm. Projemizin veritabanı LocalDB'de. SSMS `localhost`'a bağlıysa `VeterinerKlinikDb`'yi göremezsin.
> **Neden LocalDB'yi seçtik?** Visual Studio ile birlikte kurulu gelir. Projeyi açan biri (ör. hoca) ek kurulum yapmadan
> `dotnet ef database update` ile veritabanını kurabilir.

1. SSMS'i aç. **Server name**: `(localdb)\MSSQLLocalDB` · **Authentication**: Windows Authentication → **Connect**.
   - "Trust server certificate" hatası çıkarsa bağlantı ekranında *Trust server certificate* kutusunu işaretle.
2. **Databases → VeterinerKlinikDb → Tables** altında tabloları gör.
3. `dbo.Hizmetler` → sağ tık → **Select Top 1000 Rows**: seed verisini gör.
4. `dbo.Randevular` → **Columns** ve **Keys** klasörlerini aç: `PK_...` ve `FK_...` anahtarlarını gör.
5. **New Query** butonuna tıkla ve şu sorguyu çalıştır (F5). Hangi hekim hangi hizmeti veriyor:
   ```sql
   SELECT v.AdSoyad, h.Ad AS Hizmet, h.SureDakika, h.Ucret
   FROM Veterinerler v
   JOIN HizmetVeteriner hv ON hv.VeterinerlerId = v.Id
   JOIN Hizmetler h        ON h.Id = hv.HizmetlerId
   ORDER BY v.AdSoyad;
   ```
6. Hekimlerin çalışma saatleri (Gun: 1 = Pazartesi ... 5 = Cuma):
   ```sql
   SELECT v.AdSoyad, m.Gun, m.BaslangicSaati, m.BitisSaati
   FROM Musaitlikler m JOIN Veterinerler v ON v.Id = m.VeterinerId
   ORDER BY m.Gun, v.AdSoyad;
   ```
7. **Database Diagrams** → sağ tık → **New Database Diagram** → tüm tabloları seç. SSMS ER diyagramını çizer. Ekran görüntüsünü README raporu için saklayabilirsin.
8. `__EFMigrationsHistory` tablosuna bak: `IlkKurulum` migration'ının uygulandığı kayıtlı.

## Hocanın sorabileceği sorular
1. **Code First nedir, neden seçtiniz?**
   Veritabanını C# sınıflarından üretiyoruz. Şema kodla birlikte Git'te versiyonlanır, migration'larla adım adım değiştirilir ve her bilgisayarda `database update` ile aynı veritabanı kurulur.
2. **Migration nedir? Bir sütun eklemek istesem ne yaparım?**
   Sınıfa property eklerim, `dotnet ef migrations add SutunEklendi` ve `dotnet ef database update` komutlarını çalıştırırım. Var olan veri silinmez, sadece `ALTER TABLE` çalışır.
3. **Hekim ile hizmet arasındaki ilişki nasıl?**
   Çoka-çok ilişki. Bir hekim birden çok hizmet verir, bir hizmeti birden çok hekim verir. Bu yüzden `HizmetVeteriner` ara tablosu var ve EF onu iki taraftaki `ICollection`'lardan otomatik oluşturdu.
4. **Randevuda ücret neden tekrar tutuluyor?**
   Snapshot. Hizmetin fiyatı sonradan değişirse geçmiş randevuların ücreti ve ciro raporu bozulmasın diye.
5. **Randevusu olan bir hekimi silersem ne olur?**
   Silinemez (`Restrict`). Veritabanı FK hatası verir. Gün 4'te kullanıcıya anlamlı bir mesaj göstereceğiz.
6. **Para için neden `decimal`?**
   `double` ikilik tabanda yaklaşık değer saklar ve yuvarlama hatası yapar. `decimal` onluk tabanda tam saklar.
7. **Bağlantı dizesi neden `appsettings.json`'da, şifre repoya girmiyor mu?**
   LocalDB Windows kimlik doğrulaması kullanıyor, dizede parola yok. Parola olsaydı user-secrets'a koyardık.
8. **`IdentityDbContext` neden?**
   Kullanıcı, rol ve şifre hash'i tablolarını (`AspNetUsers` vb.) bizim için hazır sağlıyor. Üstelik kendi tablolarımız (`EvcilHayvan.SahipId`) bu tablolara FK ile bağlanabiliyor.

## Kendin dene
- [ ] SSMS rehberindeki 8 adımı yap.
- [ ] `Data/Migrations/` içindeki `..._IlkKurulum.cs` dosyasını aç. `CreateTable("Randevular", ...)` bloğunu bul ve hangi C# satırının hangi SQL sütununa dönüştüğünü eşleştir.
- [ ] SSMS'te `DELETE FROM Veterinerler WHERE Id = 1` çalıştırmayı **düşün**, ama çalıştırma. Şu an randevu olmadığı için silinir ve Musaitlik ile HizmetVeteriner satırları da cascade ile gider. Neden böyle olduğunu açıklayabiliyor musun?
- [ ] Deneme (sonra geri al): `Hizmet` sınıfına `public bool AktifMi { get; set; }` ekle ve `dotnet ef migrations add Deneme --project VeterinerKlinik` çalıştır. Oluşan dosyada `AddColumn` satırını gör. Ardından `dotnet ef migrations remove --project VeterinerKlinik` ile migration'ı sil ve property'yi kaldır.

## Komut özeti
```powershell
dotnet tool restore                                         # dotnet-ef aracını kur (yeni bilgisayarda)
dotnet ef migrations add <Ad> --project VeterinerKlinik --output-dir Data/Migrations
dotnet ef database update --project VeterinerKlinik
dotnet ef migrations remove --project VeterinerKlinik      # son migration uygulanmadıysa geri al
```
