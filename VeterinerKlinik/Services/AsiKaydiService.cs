using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Dtos;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// Aşı kayıtları servisi.
// AsiKaydi tablosunda "SahipId" sütunu YOK. Sahiplik, aşının bağlı olduğu hayvan üzerinden
// kontrol edilir:  a.EvcilHayvan.SahipId == kullaniciId
// (EF bunu SQL'de AsiKayitlari ile EvcilHayvanlar tablolarını JOIN ederek yapar.)
public class AsiKaydiService
{
    private readonly UygulamaDbContext _db;

    public AsiKaydiService(UygulamaDbContext db) => _db = db;

    // Aşı kaydını, hayvanıyla birlikte getirir. Başkasının hayvanına aitse null.
    public Task<AsiKaydi?> GetirAsync(int id, string kullaniciId) =>
        _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan.SahipId == kullaniciId);   // <-- SAHİPLİK

    // ---------------------------------------------------------------
    // AŞI TAKVİMİ (Gün 8): bir hayvanın aşı geçmişi + yaklaşan ve geciken dozları.
    // Başkasının hayvanıysa null (-> API'de 404).  Gün 9'da MCP "asi_takvimi" aracı da bunu kullanacak.
    //
    // Yaklaşan/geciken nasıl bulunuyor? Aynı aşı birden çok kez yapılmış olabilir
    // (Kuduz 2025, Kuduz 2026). Eski kaydın "sonraki doz" tarihi, yeni doz yapıldığı için artık geçersiz.
    // Bu yüzden her aşı ADINA göre gruplanır (GroupBy) ve sadece EN SON yapılan kayda bakılır:
    //   sonraki doz bugün veya ileride -> YAKLAŞAN,  geçmişte -> GECİKEN (yapılması unutulmuş).
    // ---------------------------------------------------------------
    public async Task<AsiTakvimiDto?> AsiTakvimiAsync(int hayvanId, string kullaniciId)
    {
        var hayvan = await _db.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == hayvanId && h.SahipId == kullaniciId);   // <-- SAHİPLİK
        if (hayvan == null) return null;

        var bugun = DateOnly.FromDateTime(DateTime.Today);

        // Aşı kayıtları zaten belleğe geldi (Include); gruplamayı bellekte yapıyoruz (LINQ to Objects).
        var dozlar = hayvan.AsiKayitlari
            .GroupBy(a => a.AsiAdi.Trim().ToLower())                          // aynı aşı = aynı grup
            .Select(g => g.OrderByDescending(a => a.YapildigiTarih).First())  // her grubun en son kaydı
            .Where(a => a.SonrakiDozTarihi.HasValue)                          // tekrar dozu olmayanlar hariç
            .Select(a => new AsiDozuDto(a.AsiAdi, a.SonrakiDozTarihi!.Value,
                                        a.SonrakiDozTarihi.Value.DayNumber - bugun.DayNumber))
            .OrderBy(d => d.DozTarihi)
            .ToList();

        return new AsiTakvimiDto(
            hayvan.Id,
            hayvan.Ad,
            hayvan.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih).Select(a => a.ToDto()).ToList(),
            dozlar.Where(d => d.KalanGun >= 0).ToList(),
            dozlar.Where(d => d.KalanGun < 0).ToList());
    }

    public async Task<IslemSonucu> EkleAsync(AsiKaydi asi, string kullaniciId)
    {
        // ÖNEMLİ IDOR NOKTASI: Formda gizli (hidden) bir "EvcilHayvanId" alanı var.
        // Kötü niyetli biri tarayıcının geliştirici araçlarıyla bu değeri başkasının hayvanının
        // id'siyle değiştirip gönderebilir. Bu yüzden "bu hayvan gerçekten senin mi?" diye soruyoruz.
        var hayvanBenimMi = await _db.EvcilHayvanlar
            .AnyAsync(h => h.Id == asi.EvcilHayvanId && h.SahipId == kullaniciId);
        if (!hayvanBenimMi) return IslemSonucu.Bulunamadi("Evcil hayvan bulunamadı.");

        var kontrol = TarihleriKontrolEt(asi);
        if (!kontrol.Basarili) return kontrol;

        _db.AsiKayitlari.Add(asi);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> GuncelleAsync(AsiKaydi guncel, string kullaniciId)
    {
        var asi = await _db.AsiKayitlari
            .FirstOrDefaultAsync(a => a.Id == guncel.Id && a.EvcilHayvan.SahipId == kullaniciId);
        if (asi == null) return IslemSonucu.Bulunamadi("Aşı kaydı bulunamadı.");

        var kontrol = TarihleriKontrolEt(guncel);
        if (!kontrol.Basarili) return kontrol;

        // EvcilHayvanId'yi KOPYALAMIYORUZ: bir aşı kaydı başka bir hayvana "taşınamaz".
        // (Formdan farklı bir hayvan id'si gelse bile dikkate alınmaz.)
        asi.AsiAdi = guncel.AsiAdi;
        asi.YapildigiTarih = guncel.YapildigiTarih;
        asi.SonrakiDozTarihi = guncel.SonrakiDozTarihi;

        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Silinen kaydın hayvan id'sini de döndürüyoruz: controller silmeden sonra
    // kullanıcıyı o hayvanın detay sayfasına geri yönlendirebilsin diye.
    public async Task<(IslemSonucu Sonuc, int HayvanId)> SilAsync(int id, string kullaniciId)
    {
        var asi = await _db.AsiKayitlari
            .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan.SahipId == kullaniciId);
        if (asi == null) return (IslemSonucu.Bulunamadi("Aşı kaydı bulunamadı."), 0);

        _db.AsiKayitlari.Remove(asi);
        await _db.SaveChangesAsync();
        return (IslemSonucu.Tamam(), asi.EvcilHayvanId);
    }

    private static IslemSonucu TarihleriKontrolEt(AsiKaydi asi)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (asi.YapildigiTarih > bugun)
            return IslemSonucu.Basarisiz("Aşının yapıldığı tarih gelecekte olamaz.");
        if (asi.SonrakiDozTarihi.HasValue && asi.SonrakiDozTarihi <= asi.YapildigiTarih)
            return IslemSonucu.Basarisiz("Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");
        return IslemSonucu.Tamam();
    }
}
