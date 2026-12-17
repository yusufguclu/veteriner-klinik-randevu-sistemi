using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// =====================================================================
// RANDEVU SERVİSİ — projenin en önemli iş kuralları burada.
//
// Bir randevu ancak şu şartların HEPSİ sağlanırsa oluşturulur:
//   1) Hayvan, giriş yapan kullanıcıya ait (sahiplik / IDOR)
//   2) Seçilen hekim bu hizmeti veriyor
//   3) Randevu gelecekte ve aynı gün içinde bitiyor
//   4) [başlangıç, başlangıç + hizmet süresi] aralığı hekimin o günkü çalışma saatlerinin İÇİNDE
//   5) Hekimin o aralıkla ÇAKIŞAN aktif (Bekliyor/Onaylandı) randevusu yok
//   6) Aynı hayvanın o aralıkla çakışan başka bir aktif randevusu yok (başka hekimde bile)
//
// UygunSaatlerAsync ve OlusturAsync AYNI kontrol metodlarını (CalismaSaatiIcindeMi, CakisiyorMu)
// kullanır. Böylece "listede gösterilen saat" ile "kaydedilmesine izin verilen saat" hep tutarlı.
// Gün 8'de REST API, Gün 9'da MCP araçları da bu iki metodu çağıracak.
// =====================================================================
public class RandevuService
{
    private readonly UygulamaDbContext _db;

    // Uygun saatler listesinde başlangıçlar 15 dakikada bir önerilir (09:00, 09:15, 09:30 ...).
    private const int SaatAdimiDakika = 15;

    // Sadece bu durumlardaki randevular saati "dolu" tutar.
    // Reddedilen, iptal edilen veya tamamlanan randevunun saati tekrar alınabilir.
    private static readonly RandevuDurumu[] AktifDurumlar = [RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi];

    public RandevuService(UygulamaDbContext db) => _db = db;

    // Belirli bir hizmeti veren hekimler (çoka-çok ilişki üzerinden).
    public Task<List<Veteriner>> HizmetiVerenHekimlerAsync(int hizmetId) =>
        _db.Veterinerler
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

    // ---------------------------------------------------------------
    // UYGUN SAATLER: hekimin o gün, o hizmet için boş olan başlangıç saatleri.
    // ---------------------------------------------------------------
    public async Task<List<TimeOnly>> UygunSaatlerAsync(int veterinerId, int hizmetId, DateOnly tarih)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null || !await HekimHizmetiVeriyorMuAsync(veterinerId, hizmetId))
            return [];   // boş liste

        var araliklar = await CalismaAraliklariAsync(veterinerId, tarih);
        var doluRandevular = await GunlukAktifRandevularAsync(r => r.VeterinerId == veterinerId, tarih);
        var simdi = DateTime.Now;

        var uygunlar = new List<TimeOnly>();
        foreach (var aralik in araliklar)
        {
            // Aralığın başından başlayıp 15'er dakika ilerliyoruz.
            // Döngü şartı: randevunun BİTİŞİ aralığın bitişini geçmemeli (hizmet süresi dahil!).
            var bas = tarih.ToDateTime(aralik.BaslangicSaati);
            var aralikSonu = tarih.ToDateTime(aralik.BitisSaati);
            for (; bas.AddMinutes(hizmet.SureDakika) <= aralikSonu; bas = bas.AddMinutes(SaatAdimiDakika))
            {
                var bit = bas.AddMinutes(hizmet.SureDakika);
                if (bas <= simdi) continue;                        // geçmiş saat (bugün için)
                if (CakisiyorMu(doluRandevular, bas, bit)) continue; // hekim o aralıkta dolu
                uygunlar.Add(TimeOnly.FromDateTime(bas));
            }
        }
        return uygunlar;
    }

    // ---------------------------------------------------------------
    // RANDEVU OLUŞTUR
    // Dönüş: (sonuç, yeni randevunun Id'si). IslemSonucu veri taşımadığı için Id'yi yanına koyduk.
    // ---------------------------------------------------------------
    public async Task<(IslemSonucu Sonuc, int RandevuId)> OlusturAsync(
        int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangic, string kullaniciId)
    {
        // 1) SAHİPLİK: hayvan bu kullanıcının mı? (değilse 404, Gün 5'teki gibi)
        var hayvan = await _db.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == evcilHayvanId && h.SahipId == kullaniciId);
        if (hayvan == null) return (IslemSonucu.Bulunamadi("Evcil hayvan bulunamadı."), 0);

        // 2) Hizmet var mı, hekim bu hizmeti veriyor mu?
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null) return (IslemSonucu.Basarisiz("Hizmet bulunamadı."), 0);
        if (!await HekimHizmetiVeriyorMuAsync(veterinerId, hizmetId))
            return (IslemSonucu.Basarisiz("Seçilen hekim bu hizmeti vermiyor."), 0);

        // 3) Zaman kuralları. Saniyeleri atıyoruz (10:30:45 -> 10:30:00).
        baslangic = new DateTime(baslangic.Year, baslangic.Month, baslangic.Day, baslangic.Hour, baslangic.Minute, 0);
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);   // SÜRE DAHİL bitiş
        if (baslangic <= DateTime.Now)
            return (IslemSonucu.Basarisiz("Geçmiş bir zamana randevu alınamaz."), 0);
        if (bitis.Date != baslangic.Date)
            return (IslemSonucu.Basarisiz("Randevu aynı gün içinde bitmelidir."), 0);

        // 4) Hekimin çalışma saatleri içinde mi?
        var tarih = DateOnly.FromDateTime(baslangic);
        var araliklar = await CalismaAraliklariAsync(veterinerId, tarih);
        if (!CalismaSaatiIcindeMi(araliklar, baslangic, bitis))
            return (IslemSonucu.Basarisiz(
                $"Hekim bu saatte çalışmıyor. Randevu ({hizmet.SureDakika} dk) hekimin çalışma saatleri içinde başlayıp bitmelidir."), 0);

        // 5) Hekimin başka bir randevusuyla çakışıyor mu?
        var hekimRandevulari = await GunlukAktifRandevularAsync(r => r.VeterinerId == veterinerId, tarih);
        if (CakisiyorMu(hekimRandevulari, baslangic, bitis))
            return (IslemSonucu.Basarisiz("Hekimin bu saatte başka bir randevusu var. Lütfen başka bir saat seçin."), 0);

        // 6) Aynı hayvanın başka bir randevusuyla çakışıyor mu? (bir hayvan aynı anda iki yerde olamaz)
        var hayvanRandevulari = await GunlukAktifRandevularAsync(r => r.EvcilHayvanId == evcilHayvanId, tarih);
        if (CakisiyorMu(hayvanRandevulari, baslangic, bitis))
            return (IslemSonucu.Basarisiz($"{hayvan.Ad} için bu saatte zaten başka bir randevu var."), 0);

        // Tüm kurallar geçti -> kaydet.
        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            BaslangicZamani = baslangic,
            // SNAPSHOT: süre ve ücret hizmetten KOPYALANIR. Admin ileride hizmetin fiyatını
            // değiştirse bile bu randevunun ücreti değişmez.
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,   // her randevu "Bekliyor" başlar; hekim/admin onaylar (Gün 7)
            OlusturmaTarihi = DateTime.Now
        };
        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        return (IslemSonucu.Tamam(), randevu.Id);
    }

    // ---------------------------------------------------------------
    // UYGUN HEKİMLER (Gün 8): "Belirli bir tarihte, seçilen hizmet için uygun hekimler".
    // Hizmeti veren her hekim için UygunSaatlerAsync çağrılır; o gün en az bir boş saati olanlar döner.
    // Yeni bir kural YAZMADIK: sayfadaki "Randevu Al" ekranının kullandığı metodun aynısı.
    // Gün 9'da MCP "uygun_saatler" aracı da bunu çağıracak.
    // ---------------------------------------------------------------
    public async Task<List<(Veteriner Hekim, List<TimeOnly> Saatler)>> UygunHekimlerAsync(int hizmetId, DateOnly tarih)
    {
        var sonuc = new List<(Veteriner, List<TimeOnly>)>();
        foreach (var hekim in await HizmetiVerenHekimlerAsync(hizmetId))
        {
            var saatler = await UygunSaatlerAsync(hekim.Id, hizmetId, tarih);
            if (saatler.Count > 0) sonuc.Add((hekim, saatler));
        }
        return sonuc;
    }

    // ---------------------------------------------------------------
    // RAPOR (Gün 8): Hizmet türüne göre randevu sayısı ve ciro.
    // LINQ GroupBy -> SQL'de GROUP BY. Count/Sum da SQL'de (COUNT, SUM) hesaplanır;
    // tüm randevular belleğe çekilmez, veritabanından sadece özet satırlar gelir.
    // CİRO = sadece TAMAMLANAN randevuların ücreti. Bekleyen/onaylı randevu henüz gerçekleşmedi,
    // iptal/red edilen hiç gerçekleşmeyecek; bunları ciroya katmak yanıltıcı olurdu.
    // Ücret, randevudaki SNAPSHOT (Gün 6): hizmetin fiyatı sonradan değişse de rapor değişmez.
    // ---------------------------------------------------------------
    public async Task<List<HizmetCiroDto>> HizmetCiroRaporuAsync(RandevuFiltresi filtre)
    {
        var satirlar = await FiltreUygula(_db.Randevular, filtre)
            .GroupBy(r => new { r.HizmetId, r.Hizmet.Ad })      // her hizmet bir grup
            .Select(g => new                                     // anonim tip: EF bunu SQL'e çevirebilir
            {
                g.Key.HizmetId,
                g.Key.Ad,
                Toplam = g.Count(),                                                       // COUNT(*)
                Tamamlanan = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),           // COUNT(CASE ...)
                IptalRed = g.Count(r => r.Durum == RandevuDurumu.IptalEdildi || r.Durum == RandevuDurumu.Reddedildi),
                Ciro = g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0m)     // SUM(CASE ...)
            })
            .OrderByDescending(s => s.Ciro).ThenBy(s => s.Ad)
            .ToListAsync();   // <-- SQL burada çalışır

        // Veritabanından gelen özet satırları DTO'ya çeviriyoruz (bu kısım bellekte).
        return satirlar
            .Select(s => new HizmetCiroDto(s.HizmetId, s.Ad, s.Toplam, s.Tamamlanan, s.IptalRed, s.Ciro))
            .ToList();
    }

    // Üyenin tüm hayvanlarının randevuları (yeniden eskiye).
    // Sahiplik randevunun HAYVANI üzerinden kontrol edilir: r.EvcilHayvan.SahipId
    // filtre (Gün 8): REST API'de üye de ?Durum=...&Baslangic=... ile süzebilsin diye. MVC sayfası filtre vermez.
    public Task<List<Randevu>> UyeRandevulariAsync(string kullaniciId, RandevuFiltresi? filtre = null) =>
        FiltreUygula(_db.Randevular.Where(r => r.EvcilHayvan.SahipId == kullaniciId), filtre)
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();

    // Üye kendi randevusunu iptal eder.
    public async Task<IslemSonucu> IptalEtAsync(int randevuId, string kullaniciId)
    {
        var randevu = await _db.Randevular
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan.SahipId == kullaniciId);   // <-- SAHİPLİK
        if (randevu == null) return IslemSonucu.Bulunamadi("Randevu bulunamadı.");

        // Durum makinesi kuralı: sadece Bekliyor veya Onaylandı -> İptalEdildi geçişi var.
        if (!AktifDurumlar.Contains(randevu.Durum))
            return IslemSonucu.Basarisiz("Sadece bekleyen veya onaylanmış randevular iptal edilebilir.");
        if (randevu.BaslangicZamani <= DateTime.Now)
            return IslemSonucu.Basarisiz("Zamanı geçmiş bir randevu iptal edilemez.");

        randevu.Durum = RandevuDurumu.IptalEdildi;   // silmiyoruz: geçmişte kayıt olarak kalsın
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Üye, kendi randevusunun detayını (muayene notu dahil) görür.
    public Task<Randevu?> UyeDetayAsync(int randevuId, string kullaniciId) =>
        _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan.SahipId == kullaniciId);   // <-- SAHİPLİK

    // =====================================================================
    // HEKİM ve ADMİN TARAFI (Gün 7)
    //
    // Yetki kuralı: Admin TÜM randevuları, hekim sadece KENDİSİNE ait randevuları yönetir.
    // "Kendisine ait" = randevunun hekim kaydının KullaniciId'si giriş yapan kullanıcı.
    // adminMi parametresini controller verir ve bunu istekten değil, hangi controller'da
    // olduğundan bilir (Admin area'sı sadece Admin rolüne açık). Kullanıcı bunu değiştiremez.
    // =====================================================================

    // Hekimin kendi "Veteriner" kaydı (yoksa null: hesabı henüz bir hekim kaydına bağlanmamış).
    public Task<Veteriner?> HekimKaydiAsync(string kullaniciId) =>
        _db.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);

    // Filtrelenmiş randevu listesi. LINQ'in gücü: sorgu adım adım KURULUR, en sonda tek bir SQL olarak çalışır.
    public Task<List<Randevu>> YonetimListesiAsync(RandevuFiltresi filtre, string kullaniciId, bool adminMi)
    {
        // IQueryable: henüz çalışmamış bir sorgu. Önce yetki şartı, sonra filtre şartları eklenir.
        // (Filtre adımları Gün 8'de FiltreUygula yardımcısına taşındı: üye listesi ve rapor da kullanıyor.)
        IQueryable<Randevu> sorgu = FiltreUygula(YetkiliRandevular(kullaniciId, adminMi), filtre);

        return sorgu
            .Include(r => r.EvcilHayvan).ThenInclude(h => h.Sahip)   // ThenInclude: ilişkinin ilişkisi
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();   // <-- SQL burada çalışır
    }

    // Hekimin/adminin göreceği detay: hayvan, sahibi, aşıları. Yetkisi yoksa null (-> 404).
    public Task<Randevu?> YonetimDetayAsync(int randevuId, string kullaniciId, bool adminMi) =>
        YetkiliRandevular(kullaniciId, adminMi)
            .Include(r => r.EvcilHayvan).ThenInclude(h => h.Sahip)
            .Include(r => r.EvcilHayvan).ThenInclude(h => h.AsiKayitlari)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

    // Hayvanın önceki TAMAMLANMIŞ muayeneleri (hekim hastanın geçmişini görsün).
    // Sadece yetki kontrolünden geçmiş bir randevunun detay sayfasından çağrılır.
    public Task<List<Randevu>> OncekiMuayenelerAsync(int evcilHayvanId, int haricRandevuId) =>
        _db.Randevular
            .Where(r => r.EvcilHayvanId == evcilHayvanId && r.Id != haricRandevuId
                        && r.Durum == RandevuDurumu.Tamamlandi)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();

    // DURUM GEÇİŞLERİ (durum makinesi). Her metod önce "şu anki durum buna izin veriyor mu?" diye bakar.

    // Bekliyor -> Onaylandı
    public async Task<IslemSonucu> OnaylaAsync(int randevuId, string kullaniciId, bool adminMi)
    {
        var randevu = await YetkiliRandevular(kullaniciId, adminMi).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null) return IslemSonucu.Bulunamadi("Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return IslemSonucu.Basarisiz($"Sadece onay bekleyen randevular onaylanabilir (şu anki durum: {randevu.Durum.Metin()}).");
        // Saati geçmiş bir talebi onaylamak anlamsız; böyle bir talep ancak reddedilebilir.
        if (randevu.BaslangicZamani <= DateTime.Now)
            return IslemSonucu.Basarisiz("Zamanı geçmiş bir randevu onaylanamaz; reddedebilirsiniz.");

        randevu.Durum = RandevuDurumu.Onaylandi;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Bekliyor -> Reddedildi  (saat boşalır, çünkü çakışma kontrolü sadece aktif randevulara bakar)
    public async Task<IslemSonucu> ReddetAsync(int randevuId, string kullaniciId, bool adminMi)
    {
        var randevu = await YetkiliRandevular(kullaniciId, adminMi).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null) return IslemSonucu.Bulunamadi("Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return IslemSonucu.Basarisiz($"Sadece onay bekleyen randevular reddedilebilir (şu anki durum: {randevu.Durum.Metin()}).");

        randevu.Durum = RandevuDurumu.Reddedildi;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Onaylandı -> Tamamlandı (muayene notuyla). Zaten Tamamlandı ise sadece not güncellenir.
    public async Task<IslemSonucu> MuayeneNotuKaydetAsync(int randevuId, string? muayeneNotu, string kullaniciId, bool adminMi)
    {
        var randevu = await YetkiliRandevular(kullaniciId, adminMi).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null) return IslemSonucu.Bulunamadi("Randevu bulunamadı.");

        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
            return IslemSonucu.Basarisiz("Muayene notu sadece onaylanmış randevulara girilebilir.");
        if (randevu.BaslangicZamani > DateTime.Now)
            return IslemSonucu.Basarisiz("Randevu saati gelmeden muayene notu girilemez.");

        // Sunucu tarafı doğrulama (formdaki required/maxlength sadece kolaylık; atlanabilir).
        muayeneNotu = muayeneNotu?.Trim();
        if (string.IsNullOrEmpty(muayeneNotu) || muayeneNotu.Length < 5)
            return IslemSonucu.Basarisiz("Muayene notu en az 5 karakter olmalıdır.");
        if (muayeneNotu.Length > 2000)
            return IslemSonucu.Basarisiz("Muayene notu en fazla 2000 karakter olabilir.");

        randevu.MuayeneNotu = muayeneNotu;
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Admin: randevuyu kalıcı olarak siler (ör. hatalı girilmiş kayıt).
    // İptal ile farkı: iptal kaydı tutar ve sadece durumu değiştirir; silme kaydı tamamen kaldırır.
    public async Task<IslemSonucu> SilAsync(int randevuId)
    {
        var randevu = await _db.Randevular.FindAsync(randevuId);
        if (randevu == null) return IslemSonucu.Bulunamadi("Randevu bulunamadı.");

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // ---------------- Yardımcılar ----------------

    // Yetki filtresi TEK YERDE: admin hepsini, hekim sadece kendininkini görür.
    // Hekimin bütün işlemleri (liste, detay, onay, red, muayene) bu sorgudan başlar;
    // başka hekimin randevusu hiç dönmediği için 404 olur (Gün 5'teki sahiplik mantığının aynısı).
    private IQueryable<Randevu> YetkiliRandevular(string kullaniciId, bool adminMi) =>
        _db.Randevular.Where(r => adminMi || r.Veteriner.KullaniciId == kullaniciId);

    // Filtre şartlarını sorguya ekler. Her .Where bir şart EKLER (SQL'de AND); null olan filtre atlanır.
    // Admin/hekim listesi, üye listesi ve ciro raporu bu TEK metodu kullanır (tarih kuralı tek yerde).
    private static IQueryable<Randevu> FiltreUygula(IQueryable<Randevu> sorgu, RandevuFiltresi? filtre)
    {
        if (filtre == null) return sorgu;

        if (filtre.Durum.HasValue)
            sorgu = sorgu.Where(r => r.Durum == filtre.Durum.Value);
        if (filtre.VeterinerId.HasValue)
            sorgu = sorgu.Where(r => r.VeterinerId == filtre.VeterinerId.Value);
        if (filtre.Baslangic.HasValue)
        {
            var bas = filtre.Baslangic.Value.ToDateTime(TimeOnly.MinValue);      // o günün 00:00'ı
            sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
        }
        if (filtre.Bitis.HasValue)
        {
            var ertesiGun = filtre.Bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);   // bitiş günü DAHİL
            sorgu = sorgu.Where(r => r.BaslangicZamani < ertesiGun);
        }
        return sorgu;
    }

    private Task<bool> HekimHizmetiVeriyorMuAsync(int veterinerId, int hizmetId) =>
        _db.Veterinerler.AnyAsync(v => v.Id == veterinerId && v.Hizmetler.Any(h => h.Id == hizmetId));

    // Hekimin o haftanın gününe ait çalışma aralıkları (ör. Pazartesi 09:00-17:00).
    private Task<List<Musaitlik>> CalismaAraliklariAsync(int veterinerId, DateOnly tarih) =>
        _db.Musaitlikler
            .Where(m => m.VeterinerId == veterinerId && m.Gun == tarih.DayOfWeek)
            .OrderBy(m => m.BaslangicSaati)
            .ToListAsync();

    // O güne ait AKTİF randevular. "kosul" ile hekime göre ya da hayvana göre süzüyoruz.
    // NEDEN çakışmayı SQL'de değil bellekte kontrol ediyoruz? Randevu.BitisZamani C#'ta hesaplanan bir
    // özellik; veritabanında böyle bir sütun yok, EF onu SQL'e çeviremez. Bir hekimin bir günde en fazla
    // birkaç randevusu olur; o günün randevularını çekip C#'ta karşılaştırmak hem basit hem yeterince hızlı.
    // (Gün içinde başlayanları çekmek yeterli, çünkü bir randevu gece yarısını geçemez.)
    private Task<List<Randevu>> GunlukAktifRandevularAsync(
        System.Linq.Expressions.Expression<Func<Randevu, bool>> kosul, DateOnly tarih)
    {
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var ertesiGun = gunBasi.AddDays(1);
        return _db.Randevular
            .Where(kosul)
            .Where(r => AktifDurumlar.Contains(r.Durum)
                        && r.BaslangicZamani >= gunBasi && r.BaslangicZamani < ertesiGun)
            .ToListAsync();
    }

    // [bas, bit) aralığı hekimin çalışma aralıklarından birinin TAMAMEN içinde mi?
    private static bool CalismaSaatiIcindeMi(List<Musaitlik> araliklar, DateTime bas, DateTime bit)
    {
        var basSaat = TimeOnly.FromDateTime(bas);
        var bitSaat = TimeOnly.FromDateTime(bit);
        return araliklar.Any(m => m.BaslangicSaati <= basSaat && bitSaat <= m.BitisSaati);
    }

    // ÇAKIŞMA FORMÜLÜ: iki aralık [A, B) ve [C, D) ancak  A < D  VE  C < B  ise çakışır.
    //   yeni: [bas, bit)   mevcut: [r.BaslangicZamani, r.BitisZamani)
    // Küçüktür (<) kullandığımız için uç uca randevular ÇAKIŞMAZ: 10:00-10:30 ile 10:30-11:00 olur.
    private static bool CakisiyorMu(List<Randevu> mevcutRandevular, DateTime bas, DateTime bit) =>
        mevcutRandevular.Any(r => bas < r.BitisZamani && r.BaslangicZamani < bit);
}
