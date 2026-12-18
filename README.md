# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | b241200058 |
| **Ad Soyad** | Muhammed Yusuf Güçlü |
| **Ders Grubu** | A |
| **GitHub** | https://github.com/yusufguclu/veteriner-klinik-randevu-sistemi |

Sakarya Üniversitesi · Web Programlama Dersi · 2026-2027 Güz Dönemi Proje Ödevi

---

## İçindekiler
1. [Proje Hakkında](#1-proje-hakkında)
2. [Kullanılan Teknolojiler ve Mimari](#2-kullanılan-teknolojiler-ve-mimari)
3. [Kurulum ve Çalıştırma](#3-kurulum-ve-çalıştırma)
4. [Roller ve Deneme Hesapları](#4-roller-ve-deneme-hesapları)
5. [Veritabanı Modeli (ER Diyagramı)](#5-veritabanı-modeli-er-diyagramı)
6. [Önemli İş Kuralları](#6-önemli-iş-kuralları)
7. [Güvenlik ve Yetkilendirme](#7-güvenlik-ve-yetkilendirme)
8. [Ekran Görüntüleri](#8-ekran-görüntüleri)
9. [REST API](#9-rest-api)
10. [MCP Sunucusu (Yapay Zekâ Entegrasyonu)](#10-mcp-sunucusu-yapay-zekâ-entegrasyonu)
11. [Ödev Gereksinimleri Kontrol Listesi](#11-ödev-gereksinimleri-kontrol-listesi)

---

## 1. Proje Hakkında

ASP.NET Core MVC (.NET 10) ile geliştirilmiş, tek bir veteriner kliniği için randevu ve hasta takip sistemidir.

- **Klinik ve hizmetler:** Kliniğin çalışma saatleri ve hizmetleri (muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım, dermatoloji) süre ve ücretleriyle tanımlanır.
- **Veteriner hekimler:**
  - Her hekimin uzmanlık alanları ve verebildiği hizmetler tanımlanır (çoka-çok ilişki).
  - Her hekimin haftalık müsaitlik saatleri tanımlanır.
  - Her hekimin kendi giriş hesabı vardır.
- **Hayvan sahipleri (üyeler):**
  - Sisteme kayıt olur ve birden fazla evcil hayvan ekler: tür, ırk, doğum tarihi, kilo, isteğe bağlı fotoğraf.
  - Hayvanlarının aşı kayıtlarını (aşı adı, tarih, sonraki doz) tutar.
- **Randevu:**
  - Üye hayvanını, hizmeti ve hekimi seçer. Sistem yalnızca **boş** saatleri gösterir.
  - Hekimin müsaitliği, mevcut randevular ve **hizmet süresi** hesaba katılır.
  - Randevu "Onay bekliyor" durumunda oluşur. İlgili hekim ya da admin onaylar veya reddeder.
  - Randevu saati gelince hekim muayene notunu girer ve randevu "Tamamlandı" olur.
- **REST API:** Hekim listeleme, uygun hekim bulma, aşı takvimi ve hizmet bazında ciro raporu gibi LINQ sorguları DTO olarak sunulur. Bazı sayfalar bu API'yi jQuery AJAX ile kullanır.
- **MCP sunucusu:** VS Code veya MCP Inspector gibi bir MCP istemcisi kliniğin işlevlerini "araç" olarak çağırabilir. Örneğin *"Pamuk'un bir sonraki aşısı ne zaman?"* sorusunun cevabını doğrudan bu uygulamadan alır.

## 2. Kullanılan Teknolojiler ve Mimari

| Katman | Teknoloji |
|---|---|
| Uygulama | ASP.NET Core MVC (.NET 10), C# |
| Veritabanı | SQL Server LocalDB, Entity Framework Core 10 (Code First + Migration), LINQ |
| Kimlik | ASP.NET Core Identity (çerez), JWT Bearer (yalnızca MCP ucu) |
| Yapay zekâ | ModelContextProtocol.AspNetCore 2.4.1 (resmî MCP C# SDK) |
| Arayüz | Razor, Bootstrap 5, jQuery, jQuery Validation (unobtrusive) |

```
VeterinerKlinik/
├── Models/            Entity sınıfları (Klinik, Hizmet, Veteriner, Musaitlik, EvcilHayvan, AsiKaydi, Randevu, Kullanici)
├── Data/              UygulamaDbContext (ilişkiler, seed), Migrations, VeriTohumlayici (roller + hesaplar)
├── Services/          İŞ KURALLARI ve SAHİPLİK KONTROLÜ (tek yer)
├── Controllers/       Üye ve genel MVC sayfaları
│   └── Api/           REST API (DTO döner)
├── Areas/Admin/       Admin paneli
├── Areas/Hekim/       Veteriner hekim paneli
├── Mcp/               MCP araçları
├── Dtos/              API/MCP veri taşıma nesneleri
├── ViewModels/        Form modelleri (validation kuralları)
└── Views/             Razor sayfaları
```

**Temel tasarım kararı:** Üç farklı giriş kapısı var: MVC sayfaları, REST API ve MCP araçları. Üçü de **aynı servis metodlarını** çağırır.

- Örneğin randevu oluşturmanın 6 kuralı yalnızca `RandevuService.OlusturAsync` içindedir.
- Sitedeki "Randevu Al" sayfası, `POST /api/randevular` ve MCP'deki `randevu_olustur` aracı bu metodu kullanır.
- Servis metodları kullanıcı Id'sini parametre olarak alır. Bu Id her zaman imzalı çerezden ya da imzalı token'dan okunur; formdan veya adresten **asla** alınmaz.

## 3. Kurulum ve Çalıştırma

Gereksinimler: .NET 10 SDK, SQL Server LocalDB (Visual Studio ile gelir). MCP testi için Node.js (`npx`) gerekir.

```powershell
git clone https://github.com/yusufguclu/veteriner-klinik-randevu-sistemi.git
cd veteriner-klinik-randevu-sistemi
dotnet tool restore

# MCP token imza anahtarı (repoda tutulmaz; kendi bilgisayarınızda user-secrets'a yazılır)
dotnet user-secrets set "Jwt:Anahtar" "buraya-en-az-32-karakterlik-rastgele-bir-metin-yazin" --project VeterinerKlinik

dotnet run --project VeterinerKlinik --launch-profile http      # http://localhost:5184
```

- `--launch-profile http`, uygulamayı **Development** ortamında başlatır. `dotnet user-secrets` ile yazılan ayarlar yalnızca Development ortamında okunur; uygulama başka bir ortamda çalıştırılırsa `Jwt:Anahtar` görülmez.
- `dotnet tool restore`, projeye ait `dotnet ef` aracını kurar. Yalnızca migration komutları için gerekir; uygulamayı çalıştırmak için şart değildir.
- Uygulama ilk açılışta veritabanını (`VeterinerKlinikDb`) migration'larla **kendisi oluşturur**. Rolleri, admin hesabını, 3 hekimi, 6 hizmeti, müsaitlikleri ve bir örnek üyeyi de ekler.
- Bağlantı dizesi `appsettings.json` içindedir ve parola içermez (Windows kimlik doğrulaması, `Trusted_Connection`).
- `Jwt:Anahtar` ayarlanmazsa uygulama yine açılır, ama her açılışta geçici bir anahtar üretir ve uyarı yazar. Bu durumda MCP token'ları yeniden başlatınca geçersiz olur.

## 4. Roller ve Deneme Hesapları

| Rol | E-posta | Şifre | Neler yapabilir |
|---|---|---|---|
| **Admin** | `b241200058@sakarya.edu.tr` | `sau` | Hizmet, hekim, müsaitlik ve klinik CRUD; tüm randevuları görme, onaylama, reddetme, silme; ciro raporu |
| **Veteriner** | `ayse.yilmaz@vetklinik.com` (ayrıca `mehmet.kaya@`, `zeynep.demir@`) | `vet123` | Yalnızca **kendi** randevularını görür, onaylar veya reddeder, muayene notu girer; hastanın aşı ve önceki muayene geçmişini görür |
| **Üye** | `uye@ornek.com` (hayvanı: Pamuk) | `uye123` | Evcil hayvan ve aşı CRUD, randevu alma ve iptal, MCP erişim anahtarı |

Yeni üyeler `/Hesap/Kayit` sayfasından kayıt olur ve otomatik olarak **Üye** rolü alır.

## 5. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KULLANICI ||--o{ EVCIL_HAYVAN : "sahibidir"
    KULLANICI |o--o| VETERINER : "giriş hesabı"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "aşıları"
    EVCIL_HAYVAN ||--o{ RANDEVU : "randevuları"
    VETERINER ||--o{ RANDEVU : "bakar"
    VETERINER ||--o{ MUSAITLIK : "çalışma saatleri"
    VETERINER }o--o{ HIZMET : "verebildiği hizmetler"
    HIZMET ||--o{ RANDEVU : "türü"

    KULLANICI {
        string Id PK "Identity (AspNetUsers)"
        string AdSoyad
        string Email
    }
    KLINIK {
        int Id PK
        string Ad
        string Adres
        time AcilisSaati
        time KapanisSaati
    }
    HIZMET {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
    }
    VETERINER {
        int Id PK
        string AdSoyad
        string Uzmanlik
        string KullaniciId FK "nullable"
    }
    MUSAITLIK {
        int Id PK
        int VeterinerId FK
        int Gun "DayOfWeek"
        time BaslangicSaati
        time BitisSaati
    }
    EVCIL_HAYVAN {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
        string SahipId FK
    }
    ASI_KAYDI {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi "nullable"
    }
    RANDEVU {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicZamani
        int SureDakika "snapshot"
        decimal Ucret "snapshot"
        int Durum "Bekliyor/Onaylandi/Reddedildi/Tamamlandi/IptalEdildi"
        string MuayeneNotu
    }
```

Diyagramın resim hali: [docs/er-diyagrami.png](docs/er-diyagrami.png)

- **Veteriner ↔ Hizmet çoka-çok ilişkidir.** EF Core bunun için ara tablo `HizmetVeteriner`'i otomatik oluşturur.
- **Randevu, süre ve ücretin kopyasını (snapshot) saklar.** Hizmetin fiyatı sonradan değişse bile geçmiş randevu ve ciro raporu doğru kalır.
- **Silme davranışları bilinçli seçildi:**
  - Randevusu olan bir hayvan, hizmet ya da hekim silinemez; kullanıcıya mesaj gösterilir.
  - Aşı kayıtları hayvanla birlikte silinir (cascade).
- **Klinik tek satırlık bir tablodur** (ödev tek kliniği kabul ediyor). Çalışma saatleri müsaitlik tanımlarını sınırlar.

## 6. Önemli İş Kuralları

**Randevu çakışma formülü.** Hizmet süresi dahil edilir:
```
yeniBaşlangıç < mevcutBitiş  VE  mevcutBaşlangıç < yeniBitiş   →  çakışma
```
Yalnızca "Onay bekliyor" ve "Onaylandı" durumundaki randevular çakışmaya sayılır. Ard arda randevular serbesttir: 10:00–10:30 ile 10:30–11:00 çakışmaz.

**Randevu oluştururken kontrol edilen 6 kural** (`RandevuService.OlusturAsync`):
1. Hayvan gerçekten bu üyenin mi? (değilse 404)
2. Seçilen hekim bu hizmeti veriyor mu?
3. Randevu zamanı gelecekte mi, ve aynı gün içinde bitiyor mu?
4. Başlangıç ve bitiş, hekimin o günkü müsaitlik aralığının içinde mi?
5. Hekimin o saatte başka bir aktif randevusu var mı?
6. Hayvanın o saatte başka bir aktif randevusu var mı?

**Durum geçişleri:**
- Onay bekliyor → **Onaylandı** veya **Reddedildi**: hekim ya da admin karar verir.
- Onaylandı → **Tamamlandı**: hekim, randevu saati gelince muayene notunu girer.
- Onay bekliyor veya Onaylandı → **İptal edildi**: üye, randevu saati gelmeden iptal eder.

**Uygun saatler** 15 dakikalık adımlarla hesaplanır. Seçilen hizmetin süresi müsaitlik aralığına sığmalı ve hiçbir aktif randevuyla çakışmamalıdır.

## 7. Güvenlik ve Yetkilendirme

- **Rol bazlı yetki:** `[Authorize(Roles = ...)]` ortak temel controller'larda tanımlıdır (`AdminTemelController`, `HekimTemelController`, `UyeTemelController`).
- **Sahiplik kontrolü (IDOR koruması):**
  - Servis sorgularında her zaman `SahipId == kullaniciId` şartı vardır. Aşı kaydı ve randevuda bu şart hayvan üzerinden uygulanır.
  - Bir üye adres çubuğunda id değiştirerek başkasının hayvanını, aşısını ya da randevusunu açmaya çalışırsa **404** alır.
  - Hekim yalnızca kendisine gelen randevuları görür; başka hekimin randevusunda da 404 alır.
- **Over-posting'e karşı:**
  - Formlar ViewModel ya da `[Bind]` kullanır.
  - API girdisi ayrı bir DTO'dur, bu yüzden istemci `Durum` veya `Ucret` gönderemez.
- **CSRF:**
  - Tüm POST formlarında `[ValidateAntiForgeryToken]` vardır.
  - Çerezle çalışan API POST'ları da aynı token'ı `RequestVerificationToken` başlığıyla ister.
- **Validation:**
  - DataAnnotations kuralları sunucuda `ModelState` ile, tarayıcıda jQuery Validation Unobtrusive ile kontrol edilir.
  - Tarih ve çakışma gibi iş kuralları serviste kontrol edilip forma mesaj olarak döner.
- **Gizli bilgiler:**
  - Bağlantı dizesinde parola yoktur.
  - JWT imza anahtarı `dotnet user-secrets` ile proje dışında saklanır.
- **Dosya yükleme:**
  - Yalnızca jpg, png ve webp kabul edilir; en fazla 2 MB.
  - Dosya adı rastgele bir Guid olur.
  - Yüklemeler `wwwroot/uploads/` altında tutulur ve git'e girmez.

## 8. Ekran Görüntüleri

### Genel ve üye
| | |
|---|---|
| ![Ana sayfa](docs/ekran-goruntuleri/01-ana-sayfa.png) Ana sayfa | ![Kayıt](docs/ekran-goruntuleri/02-kayit.png) Üye kayıt sayfası |
| ![Hekimlerimiz](docs/ekran-goruntuleri/03-hekimlerimiz-ajax.png) Hekimlerimiz: REST API + jQuery AJAX ile filtreleme ve uygun hekim bulma | ![Hayvanlarım](docs/ekran-goruntuleri/04-uye-hayvanlarim.png) Üyenin evcil hayvanları |
| ![Hayvan detay](docs/ekran-goruntuleri/05-uye-hayvan-detay-asilar.png) Hayvan detayı ve aşı kayıtları (yaklaşan/geciken doz) | ![Randevu al](docs/ekran-goruntuleri/06-uye-randevu-al.png) Randevu alma: yalnızca boş saatler listelenir |
| ![Randevularım](docs/ekran-goruntuleri/07-uye-randevularim.png) Randevularım ve durumları | ![Asistan](docs/ekran-goruntuleri/08-uye-asistan-token.png) MCP erişim anahtarı sayfası (token rapor için gizlendi) |

### Veteriner hekim paneli
| | |
|---|---|
| ![Hekim paneli](docs/ekran-goruntuleri/09-hekim-paneli.png) Hekimin yalnızca kendi randevuları, filtre ve onay/red | ![Randevu detay](docs/ekran-goruntuleri/10-hekim-randevu-detay.png) Randevu detayı: hasta bilgisi, aşı geçmişi, önceki muayeneler |

### Admin paneli
| | |
|---|---|
| ![Admin panel](docs/ekran-goruntuleri/11-admin-panel.png) Panel özeti | ![Hizmetler](docs/ekran-goruntuleri/12-admin-hizmetler.png) Hizmet CRUD |
| ![Hekim müsaitlik](docs/ekran-goruntuleri/13-admin-hekim-musaitlik.png) Hekim detayı: verdiği hizmetler ve müsaitlik saatleri | ![Randevular](docs/ekran-goruntuleri/14-admin-randevular.png) Tüm randevular (LINQ filtreleme) |
| ![Ciro raporu](docs/ekran-goruntuleri/15-admin-ciro-raporu-ajax.png) Hizmet türüne göre randevu sayısı ve ciro (API + AJAX) | ![Validation](docs/ekran-goruntuleri/16-istemci-validation.png) İstemci tarafı validation |

## 9. REST API

Tüm uçlar entity yerine **DTO** döner ve uygun durum kodunu kullanır:
- **200** başarılı
- **201** oluşturuldu
- **400** iş kuralı ya da girdi hatası
- **401** giriş yok
- **403** rol yetmiyor
- **404** kayıt yok ya da başkasına ait

| Metod | Adres | Kim | Açıklama | Durum kodları |
|---|---|---|---|---|
| GET | `/api/hizmetler` | Herkes | Hizmet listesi | 200 |
| GET | `/api/hizmetler/{id}` | Herkes | Tek hizmet | 200, 404 |
| GET | `/api/hekimler?hizmetId=&uzmanlik=` | Herkes | Tüm hekimler (LINQ ile filtre) | 200 |
| GET | `/api/hekimler/{id}` | Herkes | Tek hekim | 200, 404 |
| GET | `/api/hekimler/uygun?hizmetId=1&tarih=2026-12-21` | Herkes | Seçilen gün ve hizmet için uygun hekimler ve boş saatleri | 200, 400, 404 |
| GET | `/api/hayvanlar` | Üye | Kendi hayvanları | 200, 401, 403 |
| GET | `/api/hayvanlar/{id}/asilar` | Üye | Aşı geçmişi + yaklaşan + geciken dozlar | 200, 404 |
| GET | `/api/randevular?Durum=&VeterinerId=&Baslangic=&Bitis=` | Giriş yapmış | Rolüne göre randevular (üye: kendi, hekim: kendisine gelen, admin: hepsi) | 200, 400, 401 |
| GET | `/api/randevular/{id}` | Giriş yapmış | Tek randevu | 200, 404 |
| POST | `/api/randevular` | Üye | Randevu oluşturur ("Onay bekliyor") | **201**, 400, 404 |
| POST | `/api/randevular/{id}/iptal` | Üye | Randevuyu iptal eder | 200, 400, 404 |
| GET | `/api/raporlar/hizmet-ciro?Baslangic=&Bitis=&VeterinerId=` | Admin | Hizmet türüne göre randevu sayısı ve ciro (`GroupBy`) | 200, 400, 401, 403 |

### Örnek 1: uygun hekimler (LINQ)
```http
GET /api/hekimler/uygun?hizmetId=1&tarih=2026-12-21
```
```json
HTTP/1.1 200 OK
[
  { "hekimId": 1, "adSoyad": "Dr. Ayşe Yılmaz", "uzmanlik": "Küçük Hayvan, Cerrahi",
    "saatler": ["09:00", "09:15", "09:30", "10:15", "10:30", "...", "16:30"] },
  { "hekimId": 2, "adSoyad": "Dr. Mehmet Kaya", "uzmanlik": "Küçük Hayvan, Diş",
    "saatler": ["10:00", "10:15", "10:30", "12:00", "12:15", "...", "17:30"] },
  { "hekimId": 3, "adSoyad": "Dr. Zeynep Demir", "uzmanlik": "Egzotik Hayvan, Dermatoloji",
    "saatler": ["09:00", "09:15", "...", "12:30"] }
]
```
(Uzun saat listeleri "..." ile kısaltıldı.) Dr. Mehmet'in listesinde 10:45–11:45 arası yok, çünkü 11:00–12:00 arasında 60 dakikalık bir diş temizliği randevusu var.
Dr. Ayşe'nin listesinde 09:45 ve 10:00 yok, çünkü o gün 10:00–10:15 arasında onaylı bir randevusu var. 30 dakikalık muayene 09:45'te başlasa o randevuyla çakışırdı.

### Örnek 2: randevu oluşturma
```http
POST /api/randevular
Content-Type: application/json
RequestVerificationToken: <sayfadaki anti-forgery token>

{ "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 1, "baslangicZamani": "2026-12-24T10:00:00" }
```
```json
HTTP/1.1 201 Created
Location: http://localhost:5184/api/randevular/4011

{ "id": 4011, "baslangicZamani": "2026-12-24T10:00:00", "bitisZamani": "2026-12-24T10:30:00",
  "sureDakika": 30, "ucret": 750.00, "durum": "Bekliyor", "durumMetni": "Onay bekliyor",
  "hayvanId": 1, "hayvanAdi": "Pamuk", "hekimId": 1, "hekimAdi": "Dr. Ayşe Yılmaz",
  "hizmetId": 1, "hizmetAdi": "Genel Muayene", "muayeneNotu": null }
```
Aynı istek tekrar gönderilirse:
```json
HTTP/1.1 400 Bad Request
{ "hata": "Hekimin bu saatte başka bir randevusu var. Lütfen başka bir saat seçin." }
```

## 10. MCP Sunucusu (Yapay Zekâ Entegrasyonu)

- **Uç:** `http://localhost:5184/mcp` (Streamable HTTP, stateless). Resmî `ModelContextProtocol.AspNetCore` paketi kullanıldı.
- **Yetkilendirme:**
  - Uç yalnızca geçerli bir **JWT Bearer token** ve **Üye** rolüyle çağrılabilir. Token yoksa, bozuksa ya da içeriği değiştirilmişse **401** döner.
  - Token'ı üye, giriş yaptıktan sonra **🤖 Asistan** sayfasından alır. Token 7 gün geçerlidir ve HMAC-SHA256 ile imzalıdır.
- **Veri ayrımı:**
  - Araçlar kullanıcı Id'sini **parametre olarak almaz**; Id imzalı token'ın `sub` alanından okunur.
  - Bu yüzden her üye yalnızca kendi hayvanlarını ve randevularını görür.
- **Ortak servis katmanı:** Araçlar MVC sayfaları ve REST API ile aynı servis metodlarını çağırır.

| Araç | Parametreler | Ne yapar | Kullandığı servis |
|---|---|---|---|
| `hizmetler` | – | Hizmet listesi, süre, ücret | `HizmetService.ListeleAsync` |
| `uygun_saatler` | `hizmetId`, `tarih` | O gün boş olan hekimler ve saatleri | `RandevuService.UygunHekimlerAsync` |
| `hayvanlarim` | – | Kullanıcının evcil hayvanları | `EvcilHayvanService.ListeleAsync` |
| `asi_takvimi` | `hayvanAdi` | Geçmiş, yaklaşan ve geciken aşılar | `AsiKaydiService.AsiTakvimiAsync` |
| `randevularim` | – | Kullanıcının randevuları ve durumları | `RandevuService.UyeRandevulariAsync` |
| `randevu_olustur` ✍️ | `hayvanAdi`, `hizmetId`, `hekimId`, `tarih`, `saat` | **Veri yazar:** "Onay bekliyor" randevu oluşturur; çakışma varsa nedenini açıklar | `RandevuService.OlusturAsync` |

### MCP Inspector ile bağlanma
1. Uygulamayı çalıştırın. `uye@ornek.com` / `uye123` ile giriş yapın. **🤖 Asistan → Anahtar oluştur** deyip token'ı kopyalayın.
2. `npx @modelcontextprotocol/inspector` çalıştırın ve **Add Servers → Add manually** ile sunucuyu ekleyin:
   - Transport: `streamable-http`
   - URL: `http://localhost:5184/mcp`
3. Sunucunun **Settings → Custom Headers** bölümüne `Authorization: Bearer <token>` ekleyin, sonra bağlanın.
4. **Tools** sekmesinden `asi_takvimi` aracını `hayvanAdi = Pamuk` ile çalıştırın.

**MCP Inspector'da `asi_takvimi` aracı:** Solda 6 araç listeleniyor, ortada Pamuk'un aşı takvimi görünüyor. Sağdaki protokol kaydında `initialize`, `tools/list` ve `tools/call` mesajları yer alıyor.

![MCP Inspector – asi_takvimi](docs/ekran-goruntuleri/17-mcp-inspector.png)

**Veri yazan `randevu_olustur` aracı:** Pamuk için Dr. Mehmet Kaya'dan 24.12.2026 11:00'e "Onay bekliyor" durumunda bir randevu oluşturuldu.

![MCP Inspector – randevu_olustur](docs/ekran-goruntuleri/18-mcp-inspector-randevu-olustur.png)

### Örnek çağrı (JSON-RPC)
```http
POST /mcp
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
Content-Type: application/json
Accept: application/json, text/event-stream

{ "jsonrpc": "2.0", "id": 3, "method": "tools/call",
  "params": { "name": "asi_takvimi", "arguments": { "hayvanAdi": "Pamuk" } } }
```
Cevap (SSE `data:` satırı). Aracın döndürdüğü metin, okunabilsin diye aşağıda ayrıca açılmıştır:
```json
{ "jsonrpc": "2.0", "id": 3, "result": { "content": [ { "type": "text", "text": "{ \"HayvanId\": 1, ... }" } ] } }
```
```json
{
  "HayvanId": 1,
  "HayvanAdi": "Pamuk",
  "Gecmis": [
    { "Id": 2, "AsiAdi": "Kuduz",     "YapildigiTarih": "2026-06-03", "SonrakiDozTarihi": "2027-06-03" },
    { "Id": 1, "AsiAdi": "Karma Aşı", "YapildigiTarih": "2026-01-03", "SonrakiDozTarihi": "2027-01-03" }
  ],
  "Yaklasan": [
    { "AsiAdi": "Karma Aşı", "DozTarihi": "2027-01-03", "KalanGun": 17 },
    { "AsiAdi": "Kuduz",     "DozTarihi": "2027-06-03", "KalanGun": 168 }
  ],
  "Geciken": []
}
```
Başka bir üyenin token'ıyla aynı çağrı yapılırsa sonuç `isError: true` olur ve şu mesaj döner: *"'Pamuk' adında bir evcil hayvanınız bulunamadı."*

## 11. Ödev Gereksinimleri Kontrol Listesi

| Gereksinim | Durum | Nerede |
|---|---|---|
| Klinik, hizmet (süre/ücret), çalışma saatleri | ✅ | Admin → Klinik, Hizmetler |
| Hekim, uzmanlık, verdiği hizmetler, müsaitlik | ✅ | Admin → Hekimler → Detay |
| Üyelik, birden fazla hayvan, fotoğraf, aşı kayıtları | ✅ | Üye → Hayvanlarım |
| Randevu: müsaitlik + çakışma (hizmet süresi dahil) | ✅ | `RandevuService` |
| Onay mekanizması (Bekliyor → Onay/Red), muayene notu | ✅ | Hekim paneli, Admin → Randevular |
| Tam CRUD: Hizmet, Veteriner, Evcil Hayvan, Aşı Kaydı, Randevu | ✅ | Admin / Üye sayfaları |
| İstemci + sunucu validation | ✅ | ViewModel'ler + jQuery Validation |
| 3 rol, rol bazlı yetki, admin hesabı | ✅ | Admin / Veteriner / Üye |
| Id değiştirerek başkasının verisine erişilememesi | ✅ | Servislerde sahiplik şartı → 404 |
| REST API, LINQ filtreleme, DTO, durum kodları | ✅ | `Controllers/Api` |
| MCP: ≥3 araç, ≥1 veri yazan, yetkilendirme, kullanıcıya özel veri | ✅ | `Mcp/VeterinerAraclari.cs` (6 araç) |
| Gizli bilgiler repoda yok | ✅ | user-secrets |
