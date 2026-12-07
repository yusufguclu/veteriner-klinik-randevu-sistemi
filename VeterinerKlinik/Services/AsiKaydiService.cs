using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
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
