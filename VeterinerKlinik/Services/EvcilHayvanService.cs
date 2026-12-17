using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// =====================================================================
// EVCİL HAYVAN SERVİSİ  +  SAHİPLİK KONTROLÜ (IDOR koruması)
//
// IDOR (Insecure Direct Object Reference) = "id'yi değiştirerek başkasının verisine erişmek".
// Örnek saldırı: Ali, /EvcilHayvan/Detay/1 adresinde kendi kedisini görüyor.
// Adres çubuğuna /EvcilHayvan/Detay/2 yazarsa VELİ'nin köpeğini görebilir mi?
//
// ÇÖZÜM: Bu servisteki HER metod "kullaniciId" parametresi alır ve HER sorguya
//        "h.SahipId == kullaniciId" şartı eklenir. Böylece başkasının hayvanı
//        sorgudan hiç dönmez; controller da "bulunamadı" (404) der.
//
// kullaniciId NEREDEN gelir? Formdan DEĞİL (form değiştirilebilir), giriş çerezinden
// (controller'da _kullaniciYonetici.GetUserId(User)). Çerez sunucu tarafından imzalı
// olduğu için kullanıcı onu değiştiremez.
// =====================================================================
public class EvcilHayvanService
{
    private readonly UygulamaDbContext _db;
    private readonly IWebHostEnvironment _ortam;   // wwwroot klasörünün diskteki yerini bulmak için

    // Fotoğraf kuralları (sabit = const: değeri program boyunca değişmez)
    private const long MaksFotografBoyutu = 2 * 1024 * 1024;   // 2 MB
    private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];
    private const string FotografKlasoru = "uploads/hayvanlar";

    public EvcilHayvanService(UygulamaDbContext db, IWebHostEnvironment ortam)
    {
        _db = db;
        _ortam = ortam;
    }

    // Sadece BU kullanıcının hayvanları. Aşı kayıtları da gelsin (listede "sonraki aşı" gösteriyoruz).
    public Task<List<EvcilHayvan>> ListeleAsync(string kullaniciId) =>
        _db.EvcilHayvanlar
            .Where(h => h.SahipId == kullaniciId)          // <-- SAHİPLİK ŞARTI
            .Include(h => h.AsiKayitlari)
            .OrderBy(h => h.Ad)
            .ToListAsync();

    // Hem id hem sahip tutmalı. Başkasının hayvanıysa null döner (sanki hiç yokmuş gibi).
    public Task<EvcilHayvan?> GetirAsync(int id, string kullaniciId) =>
        _db.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == kullaniciId);   // <-- SAHİPLİK ŞARTI

    // ADA GÖRE BULMA (Gün 9): MCP'de kullanıcı "Pamuk'un aşısı ne zaman?" diye sorar; id bilmez.
    // Sadece BU kullanıcının hayvanları arasında aranır -> başkasının "Pamuk"u asla bulunmaz.
    // Karşılaştırma Türkçe kültürüyle ve büyük/küçük harf duyarsız: "PAMUK" = "pamuk", "IŞIK" = "ışık".
    // (Veritabanı karşılaştırması İ/ı harflerini Türkçe kurallarla bilmeyebilir; üyenin hayvan sayısı az
    //  olduğu için listeyi çekip bellekte karşılaştırmak hem doğru hem yeterince hızlı.)
    // Aynı adda birden fazla hayvan olabilir; bu yüzden liste döner, karar çağırana kalır.
    public async Task<List<EvcilHayvan>> AdaGoreBulAsync(string ad, string kullaniciId)
    {
        var turkce = new System.Globalization.CultureInfo("tr-TR");
        var aranan = ad.Trim();
        var hayvanlar = await ListeleAsync(kullaniciId);
        return hayvanlar
            .Where(h => string.Compare(h.Ad.Trim(), aranan, turkce, System.Globalization.CompareOptions.IgnoreCase) == 0)
            .ToList();
    }

    public async Task<IslemSonucu> EkleAsync(EvcilHayvan hayvan, IFormFile? fotograf, string kullaniciId)
    {
        var kontrol = BilgileriKontrolEt(hayvan, fotograf);
        if (!kontrol.Basarili) return kontrol;

        // Sahip, formdan değil giriş yapan kullanıcıdan atanır.
        // Böylece kimse "başkası adına" hayvan kaydedemez.
        hayvan.SahipId = kullaniciId;

        if (fotograf != null)
            hayvan.FotografYolu = await FotografKaydetAsync(fotograf);

        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> GuncelleAsync(EvcilHayvan guncel, IFormFile? fotograf, bool fotografiKaldir, string kullaniciId)
    {
        // Önce kaydı SAHİPLİK ŞARTIYLA bul. Başkasınınsa "bulunamadı" de.
        var hayvan = await _db.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == guncel.Id && h.SahipId == kullaniciId);
        if (hayvan == null) return IslemSonucu.Bulunamadi("Evcil hayvan bulunamadı.");

        var kontrol = BilgileriKontrolEt(guncel, fotograf);
        if (!kontrol.Basarili) return kontrol;

        // Sadece değişmesine izin verilen alanları kopyala (SahipId'ye DOKUNMUYORUZ).
        hayvan.Ad = guncel.Ad;
        hayvan.Tur = guncel.Tur;
        hayvan.Irk = guncel.Irk;
        hayvan.DogumTarihi = guncel.DogumTarihi;
        hayvan.Kilo = guncel.Kilo;

        string? silinecekDosya = null;
        if (fotograf != null)
        {
            // Yeni fotoğraf yüklendiyse eskisi silinecek.
            silinecekDosya = hayvan.FotografYolu;
            hayvan.FotografYolu = await FotografKaydetAsync(fotograf);
        }
        else if (fotografiKaldir)
        {
            silinecekDosya = hayvan.FotografYolu;
            hayvan.FotografYolu = null;
        }

        await _db.SaveChangesAsync();
        // Dosyayı veritabanı kaydı BAŞARILI olduktan sonra siliyoruz
        // (kayıt hata verseydi eski fotoğraf kaybolmasın).
        FotografSil(silinecekDosya);
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id, string kullaniciId)
    {
        var hayvan = await _db.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == kullaniciId);   // <-- SAHİPLİK ŞARTI
        if (hayvan == null) return IslemSonucu.Bulunamadi("Evcil hayvan bulunamadı.");

        // İŞ KURALI: Randevusu olan hayvan silinemez.
        // Veritabanında Randevu -> EvcilHayvan ilişkisi CASCADE: hayvan silinirse randevuları da
        // SESSİZCE silinirdi (muayene notları, ciro geçmişi kaybolurdu). Bunu burada engelliyoruz.
        if (await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
            return IslemSonucu.Basarisiz("Bu hayvana ait randevular olduğu için silinemez.");

        // Aşı kayıtları ise CASCADE ile hayvanla birlikte silinir (hayvansız aşı kaydı anlamsız).
        var fotograf = hayvan.FotografYolu;
        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();
        FotografSil(fotograf);
        return IslemSonucu.Tamam();
    }

    // ---------------- Yardımcı metodlar (private: sadece bu sınıf kullanır) ----------------

    // Ortak kurallar: hem Ekle hem Güncelle'de aynı kontroller.
    private static IslemSonucu BilgileriKontrolEt(EvcilHayvan hayvan, IFormFile? fotograf)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (hayvan.DogumTarihi > bugun)
            return IslemSonucu.Basarisiz("Doğum tarihi gelecekte olamaz.");
        if (hayvan.DogumTarihi < bugun.AddYears(-50))
            return IslemSonucu.Basarisiz("Doğum tarihi 50 yıldan daha eski olamaz.");

        if (fotograf != null)
        {
            // Path.GetExtension("kedim.JPG") -> ".JPG" ; ToLowerInvariant -> ".jpg"
            var uzanti = Path.GetExtension(fotograf.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti) || !fotograf.ContentType.StartsWith("image/"))
                return IslemSonucu.Basarisiz("Fotoğraf yalnızca JPG, PNG veya WEBP olabilir.");
            if (fotograf.Length == 0)
                return IslemSonucu.Basarisiz("Fotoğraf dosyası boş.");
            if (fotograf.Length > MaksFotografBoyutu)
                return IslemSonucu.Basarisiz("Fotoğraf en fazla 2 MB olabilir.");
        }
        return IslemSonucu.Tamam();
    }

    // Dosyayı wwwroot/uploads/hayvanlar içine RASTGELE bir adla kaydeder, tarayıcı yolunu döner.
    // NEDEN kullanıcının dosya adını kullanmıyoruz?
    //  - "../../Program.cs" gibi adlarla başka klasöre yazmaya çalışabilir (path traversal),
    //  - iki kişi "kedi.jpg" yüklerse biri diğerinin dosyasının üzerine yazar.
    // Guid: dünyada tekrarı neredeyse imkânsız 32 karakterlik rastgele kimlik.
    private async Task<string> FotografKaydetAsync(IFormFile fotograf)
    {
        var klasor = Path.Combine(_ortam.WebRootPath, FotografKlasoru);
        Directory.CreateDirectory(klasor);   // klasör yoksa oluşturur, varsa bir şey yapmaz

        var dosyaAdi = $"{Guid.NewGuid():N}{Path.GetExtension(fotograf.FileName).ToLowerInvariant()}";
        var tamYol = Path.Combine(klasor, dosyaAdi);

        // "using": iş bitince dosya akışı (stream) otomatik kapatılır.
        await using var akis = new FileStream(tamYol, FileMode.Create);
        await fotograf.CopyToAsync(akis);

        return $"/{FotografKlasoru}/{dosyaAdi}";   // ör. /uploads/hayvanlar/3f2a....jpg
    }

    private void FotografSil(string? yol)
    {
        // Sadece bizim fotoğraf klasörümüzdeki dosyaları sil (güvenlik: başka dosyaya dokunma).
        if (string.IsNullOrEmpty(yol) || !yol.StartsWith($"/{FotografKlasoru}/")) return;

        var tamYol = Path.Combine(_ortam.WebRootPath, yol.TrimStart('/'));
        if (File.Exists(tamYol)) File.Delete(tamYol);
    }
}
