using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

public class VeterinerService
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYonetici;

    public VeterinerService(UygulamaDbContext db, UserManager<Kullanici> kullaniciYonetici)
    {
        _db = db;
        _kullaniciYonetici = kullaniciYonetici;
    }

    public Task<List<Veteriner>> ListeleAsync() =>
        _db.Veterinerler
           .Include(v => v.Hizmetler)
           .Include(v => v.Kullanici)
           .OrderBy(v => v.AdSoyad)
           .ToListAsync();

    // REST API (Gün 8): hekimleri LINQ ile filtreleyerek listeler. İki filtre de isteğe bağlı.
    //   hizmetId  -> sadece o hizmeti verebilen hekimler (çoka-çok: Any -> SQL'de EXISTS)
    //   uzmanlik  -> uzmanlık metninde geçenler (Contains -> SQL'de LIKE '%...%')
    public Task<List<Veteriner>> AraAsync(int? hizmetId, string? uzmanlik)
    {
        IQueryable<Veteriner> sorgu = _db.Veterinerler.Include(v => v.Hizmetler);
        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));
        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var aranan = uzmanlik.Trim();
            sorgu = sorgu.Where(v => v.Uzmanlik.Contains(aranan));
        }
        return sorgu.OrderBy(v => v.AdSoyad).ToListAsync();
    }

    // Detay sayfası için hekimi hizmetleri, müsaitlikleri ve hesabıyla birlikte getirir.
    public Task<Veteriner?> DetayGetirAsync(int id) =>
        _db.Veterinerler
           .Include(v => v.Hizmetler)
           .Include(v => v.Musaitlikler)
           .Include(v => v.Kullanici)
           .FirstOrDefaultAsync(v => v.Id == id);

    // Yeni hekim ekler. email/sifre verilirse hekim için Veteriner rolünde giriş hesabı da açar.
    public async Task<IslemSonucu> EkleAsync(Veteriner veteriner, List<int> hizmetIdleri, string? email, string? sifre)
    {
        // Önce hesabı açıyoruz: hesap açılamazsa (ör. e-posta zaten kayıtlı) hekim kaydı da
        // yapılmamış olur; yarım kalmış veri oluşmaz.
        if (!string.IsNullOrWhiteSpace(email))
        {
            var hesapSonucu = await HesapAcAsync(veteriner, email, sifre);
            if (!hesapSonucu.Basarili) return hesapSonucu;
        }

        veteriner.Hizmetler = await SeciliHizmetleriGetirAsync(hizmetIdleri);
        _db.Veterinerler.Add(veteriner);
        await _db.SaveChangesAsync();   // Veterinerler + HizmetVeteriner ara tablosuna INSERT.
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> GuncelleAsync(Veteriner guncel, List<int> hizmetIdleri, string? email, string? sifre)
    {
        var veteriner = await _db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == guncel.Id);
        if (veteriner == null) return IslemSonucu.Basarisiz("Hekim bulunamadı.");

        // Hesabı yoksa ve formda e-posta girildiyse şimdi hesap aç.
        if (veteriner.KullaniciId == null && !string.IsNullOrWhiteSpace(email))
        {
            var hesapSonucu = await HesapAcAsync(veteriner, email, sifre);
            if (!hesapSonucu.Basarili) return hesapSonucu;
        }

        veteriner.AdSoyad = guncel.AdSoyad;
        veteriner.Uzmanlik = guncel.Uzmanlik;
        veteriner.Telefon = guncel.Telefon;

        // Çoka-çok güncelleme: eski hizmet listesini temizle, seçilenleri ekle.
        // EF farkı hesaplar: kaldırılanlar için ara tablodan DELETE, yeniler için INSERT üretir.
        veteriner.Hizmetler.Clear();
        foreach (var h in await SeciliHizmetleriGetirAsync(hizmetIdleri))
            veteriner.Hizmetler.Add(h);

        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var veteriner = await _db.Veterinerler.FindAsync(id);
        if (veteriner == null) return IslemSonucu.Basarisiz("Hekim bulunamadı.");

        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
            return IslemSonucu.Basarisiz("Bu hekime ait randevular olduğu için silinemez.");

        var kullaniciId = veteriner.KullaniciId;
        _db.Veterinerler.Remove(veteriner);   // Müsaitlikleri ve ara tablo satırları Cascade ile silinir.
        await _db.SaveChangesAsync();

        // Hekimin giriş hesabını da sil: hekimi olmayan bir "Veteriner" hesabı kalmasın.
        if (kullaniciId != null)
        {
            var hesap = await _kullaniciYonetici.FindByIdAsync(kullaniciId);
            if (hesap != null) await _kullaniciYonetici.DeleteAsync(hesap);
        }
        return IslemSonucu.Tamam();
    }

    // ---------------- MÜSAİTLİK (çalışma saatleri) ----------------
    public async Task<IslemSonucu> MusaitlikEkleAsync(int veterinerId, DayOfWeek gun, TimeOnly baslangic, TimeOnly bitis)
    {
        if (!await _db.Veterinerler.AnyAsync(v => v.Id == veterinerId))
            return IslemSonucu.Basarisiz("Hekim bulunamadı.");

        // KURAL 1: Bitiş başlangıçtan sonra olmalı.
        if (bitis <= baslangic)
            return IslemSonucu.Basarisiz("Bitiş saati başlangıç saatinden sonra olmalıdır.");

        // KURAL 2: Kliniğin çalışma saatleri dışına taşmamalı.
        var klinik = await _db.Klinikler.OrderBy(k => k.Id).FirstAsync();
        if (baslangic < klinik.AcilisSaati || bitis > klinik.KapanisSaati)
            return IslemSonucu.Basarisiz($"Çalışma saati, kliniğin açık olduğu {klinik.AcilisSaati:HH\\:mm}-{klinik.KapanisSaati:HH\\:mm} aralığında olmalıdır.");

        // KURAL 3: Aynı gün, var olan bir aralıkla ÇAKIŞMAMALI.
        // İki aralık [A, B) ve [C, D) çakışır  <=>  A < D  VE  C < B
        // (Gün 6'da randevu çakışmasında da AYNI formülü kullanacağız.)
        bool cakisma = await _db.Musaitlikler.AnyAsync(m =>
            m.VeterinerId == veterinerId && m.Gun == gun &&
            baslangic < m.BitisSaati && m.BaslangicSaati < bitis);
        if (cakisma)
            return IslemSonucu.Basarisiz("Bu gün için girilen saat aralığı, hekimin mevcut çalışma saatleriyle çakışıyor.");

        _db.Musaitlikler.Add(new Musaitlik { VeterinerId = veterinerId, Gun = gun, BaslangicSaati = baslangic, BitisSaati = bitis });
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Silinen satırın hekim Id'sini döner (detay sayfasına geri dönebilmek için).
    public async Task<int?> MusaitlikSilAsync(int musaitlikId)
    {
        var m = await _db.Musaitlikler.FindAsync(musaitlikId);
        if (m == null) return null;
        _db.Musaitlikler.Remove(m);
        await _db.SaveChangesAsync();
        return m.VeterinerId;
    }

    // ---------------- Yardımcı metodlar ----------------
    private Task<List<Hizmet>> SeciliHizmetleriGetirAsync(List<int> idler) =>
        // Contains -> SQL'de "WHERE Id IN (1, 3, 5)" olur.
        _db.Hizmetler.Where(h => idler.Contains(h.Id)).ToListAsync();

    private async Task<IslemSonucu> HesapAcAsync(Veteriner veteriner, string email, string? sifre)
    {
        if (string.IsNullOrWhiteSpace(sifre))
            return IslemSonucu.Basarisiz("Giriş hesabı açmak için şifre de girilmelidir.");

        var hesap = new Kullanici { UserName = email, Email = email, AdSoyad = veteriner.AdSoyad, EmailConfirmed = true };
        var sonuc = await _kullaniciYonetici.CreateAsync(hesap, sifre);
        if (!sonuc.Succeeded)
        {
            var mesaj = sonuc.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail")
                ? "Bu e-posta adresiyle zaten bir hesap var."
                : string.Join(" ", sonuc.Errors.Select(e => e.Description));
            return IslemSonucu.Basarisiz(mesaj);
        }
        await _kullaniciYonetici.AddToRoleAsync(hesap, Roller.Veteriner);
        veteriner.KullaniciId = hesap.Id;   // Hekim kaydını hesaba bağla.
        return IslemSonucu.Tamam();
    }
}
