using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// Klinik bilgileri (tek satır) ve admin paneli özet sayıları.
public class KlinikService
{
    private readonly UygulamaDbContext _db;
    private readonly UserManager<Kullanici> _kullaniciYonetici;

    public KlinikService(UygulamaDbContext db, UserManager<Kullanici> kullaniciYonetici)
    {
        _db = db;
        _kullaniciYonetici = kullaniciYonetici;
    }

    public Task<Klinik> GetirAsync() => _db.Klinikler.OrderBy(k => k.Id).FirstAsync();

    public async Task<IslemSonucu> GuncelleAsync(Klinik guncel)
    {
        if (guncel.KapanisSaati <= guncel.AcilisSaati)
            return IslemSonucu.Basarisiz("Kapanış saati açılış saatinden sonra olmalıdır.");

        var klinik = await GetirAsync();
        klinik.Ad = guncel.Ad;
        klinik.Adres = guncel.Adres;
        klinik.Telefon = guncel.Telefon;
        klinik.AcilisSaati = guncel.AcilisSaati;
        klinik.KapanisSaati = guncel.KapanisSaati;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Admin paneli ana sayfasındaki sayılar. Her CountAsync bir "SELECT COUNT(*)" sorgusudur.
    public async Task<(int Hizmet, int Veteriner, int Uye, int Hayvan, int BekleyenRandevu)> OzetAsync()
    {
        var uyeSayisi = (await _kullaniciYonetici.GetUsersInRoleAsync(Roller.Uye)).Count;
        return (
            await _db.Hizmetler.CountAsync(),
            await _db.Veterinerler.CountAsync(),
            uyeSayisi,
            await _db.EvcilHayvanlar.CountAsync(),
            await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor));
    }
}
