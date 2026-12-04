using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// =====================================================================
// SERVİS KATMANI: İş kuralları burada yazılır, controller'da DEĞİL.
// NEDEN? Aynı işlemi 3 farklı yerden çağıracağız:
//   MVC sayfaları (bugün), REST API (Gün 8), MCP araçları (Gün 9).
// Kural tek yerde olursa, değiştiğinde üç yeri ayrı ayrı güncellemek gerekmez.
// Controller'ın görevi sadece: isteği al -> servisi çağır -> sonucu göster.
// =====================================================================
public class HizmetService
{
    private readonly UygulamaDbContext _db;

    public HizmetService(UygulamaDbContext db) => _db = db;

    public Task<List<Hizmet>> ListeleAsync() =>
        _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();

    // Include: ilişkili tabloyu da aynı sorguda getir (SQL'de JOIN olur).
    // Include yazmasaydık h.Veterinerler boş gelirdi.
    public Task<Hizmet?> GetirAsync(int id) =>
        _db.Hizmetler.Include(h => h.Veterinerler).FirstOrDefaultAsync(h => h.Id == id);

    public async Task EkleAsync(Hizmet hizmet)
    {
        _db.Hizmetler.Add(hizmet);     // EF'e "bunu ekleyeceğim" der (henüz SQL çalışmaz).
        await _db.SaveChangesAsync();  // INSERT komutu burada veritabanına gider.
    }

    public async Task<IslemSonucu> GuncelleAsync(Hizmet guncel)
    {
        var hizmet = await _db.Hizmetler.FindAsync(guncel.Id);
        if (hizmet == null) return IslemSonucu.Basarisiz("Hizmet bulunamadı.");

        // Sadece formdan gelmesi gereken alanları kopyalıyoruz.
        hizmet.Ad = guncel.Ad;
        hizmet.Aciklama = guncel.Aciklama;
        hizmet.SureDakika = guncel.SureDakika;
        hizmet.Ucret = guncel.Ucret;
        // Not: Geçmiş randevuların ücreti DEĞİŞMEZ, çünkü randevu kendi ücret kopyasını tutuyor.

        await _db.SaveChangesAsync();  // EF değişen alanları fark eder, UPDATE üretir.
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return IslemSonucu.Basarisiz("Hizmet bulunamadı.");

        // İŞ KURALI: Randevusu olan hizmet silinemez (geçmiş kayıtlar ve ciro raporu bozulur).
        // Veritabanı da Restrict ile bunu engelliyor; ama burada önceden kontrol edip
        // kullanıcıya anlaşılır bir mesaj veriyoruz (aksi halde çirkin bir SQL hatası çıkardı).
        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
            return IslemSonucu.Basarisiz("Bu hizmete ait randevular olduğu için silinemez.");

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }
}
