using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

// =====================================================================
// Uygulama her açıldığında çalışır (Program.cs'ten çağrılır).
// NEDEN HasData ile değil de burada?
//   Kullanıcı şifreleri düz metin değil HASH olarak saklanır. Hash'i üreten
//   UserManager'dır; HasData (migration) içinde UserManager kullanılamaz.
// Her adım "yoksa oluştur" mantığıyla yazıldı: uygulama 100 kez açılsa da
// aynı kullanıcı ikinci kez eklenmez.
// =====================================================================
public static class VeriTohumlayici
{
    public static async Task TohumlaAsync(IServiceProvider servisler)
    {
        // DbContext ve UserManager "Scoped" servislerdir (her HTTP isteğine bir tane).
        // Uygulama açılışında bir istek olmadığından kendimiz bir kapsam (scope) açıyoruz.
        using var kapsam = servisler.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
        var kullaniciYonetici = kapsam.ServiceProvider.GetRequiredService<UserManager<Kullanici>>();
        var rolYonetici = kapsam.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        // 1) Uygulanmamış migration varsa uygula (veritabanı yoksa oluşturur).
        //    Böylece projeyi açan kişi "database update" yazmayı unutsa bile çalışır.
        await db.Database.MigrateAsync();

        // 2) Roller
        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await rolYonetici.RoleExistsAsync(rol))
                await rolYonetici.CreateAsync(new IdentityRole(rol));
        }

        // 3) Admin (ödev şartı: ogrencinumarasi@sakarya.edu.tr / sau)
        await KullaniciOlusturAsync(kullaniciYonetici, "b241200058@sakarya.edu.tr", "sau", "Sistem Yöneticisi", Roller.Admin);

        // 4) Seed'deki 3 hekime giriş hesabı aç ve Veteriner kaydına bağla (KullaniciId).
        var hekimHesaplari = new (int VeterinerId, string Email, string AdSoyad)[]
        {
            (1, "ayse.yilmaz@vetklinik.com", "Dr. Ayşe Yılmaz"),
            (2, "mehmet.kaya@vetklinik.com", "Dr. Mehmet Kaya"),
            (3, "zeynep.demir@vetklinik.com", "Dr. Zeynep Demir"),
        };
        foreach (var h in hekimHesaplari)
        {
            var hesap = await KullaniciOlusturAsync(kullaniciYonetici, h.Email, "vet123", h.AdSoyad, Roller.Veteriner);
            var veteriner = await db.Veterinerler.FindAsync(h.VeterinerId);
            if (veteriner != null && veteriner.KullaniciId == null)
            {
                veteriner.KullaniciId = hesap.Id;
                await db.SaveChangesAsync();
            }
        }

        // 5) Deneme için bir hayvan sahibi (Üye) ve hayvanı "Pamuk" + aşı kayıtları.
        //    Gün 9'daki MCP örneği: "Pamuk'un bir sonraki aşısı ne zaman?"
        var uye = await KullaniciOlusturAsync(kullaniciYonetici, "uye@ornek.com", "uye123", "Ali Veli", Roller.Uye);
        if (!await db.EvcilHayvanlar.AnyAsync(e => e.SahipId == uye.Id))
        {
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            var pamuk = new EvcilHayvan
            {
                Ad = "Pamuk", Tur = "Kedi", Irk = "Van Kedisi",
                DogumTarihi = bugun.AddYears(-2), Kilo = 4.2m, SahipId = uye.Id
            };
            pamuk.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Karma Aşı", YapildigiTarih = bugun.AddMonths(-11), SonrakiDozTarihi = bugun.AddMonths(1) });
            pamuk.AsiKayitlari.Add(new AsiKaydi { AsiAdi = "Kuduz", YapildigiTarih = bugun.AddMonths(-6), SonrakiDozTarihi = bugun.AddMonths(6) });
            db.EvcilHayvanlar.Add(pamuk);   // Aşı kayıtları da ilişki sayesinde birlikte eklenir.
            await db.SaveChangesAsync();
        }
    }

    // E-postaya sahip kullanıcı yoksa oluşturur ve role ekler; varsa olanı döner.
    private static async Task<Kullanici> KullaniciOlusturAsync(
        UserManager<Kullanici> kullaniciYonetici, string email, string sifre, string adSoyad, string rol)
    {
        var kullanici = await kullaniciYonetici.FindByEmailAsync(email);
        if (kullanici == null)
        {
            kullanici = new Kullanici { UserName = email, Email = email, AdSoyad = adSoyad, EmailConfirmed = true };
            // CreateAsync şifreyi hash'leyip AspNetUsers tablosuna kaydeder.
            var sonuc = await kullaniciYonetici.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
                throw new Exception($"{email} oluşturulamadı: " + string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        }
        if (!await kullaniciYonetici.IsInRoleAsync(kullanici, rol))
            await kullaniciYonetici.AddToRoleAsync(kullanici, rol);   // AspNetUserRoles tablosuna satır ekler.
        return kullanici;
    }
}
