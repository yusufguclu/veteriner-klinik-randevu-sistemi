using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

// =====================================================================
// DbContext = C# kodu ile veritabanı arasındaki köprü.
//  - Her DbSet<T> veritabanında bir TABLOYA karşılık gelir.
//  - LINQ ile yazdığımız sorguları (context.Hizmetler.Where(...)) SQL'e çevirir.
//  - Değişiklikleri takip eder, SaveChanges() deyince INSERT/UPDATE/DELETE üretir.
//
// IdentityDbContext<Kullanici>'dan kalıtım alıyoruz: böylece Identity'nin
// tabloları (AspNetUsers, AspNetRoles, AspNetUserRoles...) da bu veritabanında oluşur.
// =====================================================================
public class UygulamaDbContext : IdentityDbContext<Kullanici>
{
    // Ayarları (hangi veritabanı, bağlantı dizesi) Program.cs'ten DI ile alır.
    public UygulamaDbContext(DbContextOptions<UygulamaDbContext> options) : base(options) { }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    // Fluent API: Attribute'larla ([Required] vb.) anlatılamayan kuralları burada yazarız.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ÖNEMLİ: Identity tablolarının ayarları için base mutlaka çağrılmalı.
        base.OnModelCreating(modelBuilder);

        // ---------- İLİŞKİLER ve SİLME DAVRANIŞLARI ----------
        // "Silme davranışı" = bağlı olunan kayıt silinince bu kayda ne olsun?
        //   Cascade  : onu da sil        Restrict : silmeye izin verme (hata ver)
        //   SetNull  : FK alanını NULL yap

        modelBuilder.Entity<Randevu>(e =>
        {
            // Hayvan silinirse randevuları da silinsin.
            e.HasOne(r => r.EvcilHayvan).WithMany(h => h.Randevular)
             .HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Cascade);

            // Randevusu olan hekim veya hizmet SİLİNEMESİN (geçmiş kayıtlar ve ciro raporu bozulmasın).
            e.HasOne(r => r.Veteriner).WithMany(v => v.Randevular)
             .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(r => r.Hizmet).WithMany()
             .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);

            // İndeks: çakışma kontrolünde sık sık "bu hekimin şu tarihteki randevuları"
            // sorgulanacak; indeks bu aramayı hızlandırır (kitabın arkasındaki dizin gibi).
            e.HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });
        });

        modelBuilder.Entity<EvcilHayvan>()
            .HasOne(h => h.Sahip).WithMany(k => k.EvcilHayvanlar)
            .HasForeignKey(h => h.SahipId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Veteriner>(e =>
        {
            // Hesap silinirse hekim kaydı kalsın, sadece bağlantı kopsun.
            e.HasOne(v => v.Kullanici).WithMany()
             .HasForeignKey(v => v.KullaniciId).OnDelete(DeleteBehavior.SetNull);

            // Bir hesap en fazla bir hekime bağlanabilir.
            e.HasIndex(v => v.KullaniciId).IsUnique();

            // Çoka-çok: EF "HizmetVeteriner" adlı ara tabloyu kendisi oluşturur.
            // Ara tablonun başlangıç verisi de burada veriliyor (hangi hekim hangi hizmeti verir).
            e.HasMany(v => v.Hizmetler).WithMany(h => h.Veterinerler)
             .UsingEntity(j => j.HasData(
                 // Dr. Ayşe Yılmaz: Muayene, Aşı, Kısırlaştırma
                 new { VeterinerlerId = 1, HizmetlerId = 1 },
                 new { VeterinerlerId = 1, HizmetlerId = 2 },
                 new { VeterinerlerId = 1, HizmetlerId = 3 },
                 // Dr. Mehmet Kaya: Muayene, Aşı, Diş Temizliği
                 new { VeterinerlerId = 2, HizmetlerId = 1 },
                 new { VeterinerlerId = 2, HizmetlerId = 2 },
                 new { VeterinerlerId = 2, HizmetlerId = 4 },
                 // Dr. Zeynep Demir: Muayene, Tıraş ve Bakım, Dermatoloji Kontrolü
                 new { VeterinerlerId = 3, HizmetlerId = 1 },
                 new { VeterinerlerId = 3, HizmetlerId = 5 },
                 new { VeterinerlerId = 3, HizmetlerId = 6 }));
        });

        // ---------- SEED (başlangıç verisi) ----------
        // HasData ile verilen satırlar MIGRATION'ın içine yazılır; veritabanı oluşurken eklenir.
        // Id'leri elle veriyoruz çünkü EF her çalıştırmada aynı veriyi tanıyabilmeli.
        // Kullanıcılar ve roller burada DEĞİL, Gün 3'te eklenecek (şifre hash'lemek için
        // UserManager gerekiyor).

        modelBuilder.Entity<Klinik>().HasData(new Klinik
        {
            Id = 1,
            Ad = "Sakarya Pati Veteriner Kliniği",
            Adres = "Serdivan / Sakarya",
            Telefon = "0264 000 00 00",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(18, 0)
        });

        modelBuilder.Entity<Hizmet>().HasData(
            new Hizmet { Id = 1, Ad = "Genel Muayene", SureDakika = 30, Ucret = 750, Aciklama = "Genel sağlık kontrolü" },
            new Hizmet { Id = 2, Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 500, Aciklama = "Karma, kuduz, iç-dış parazit vb." },
            new Hizmet { Id = 3, Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 6000, Aciklama = "Cerrahi operasyon" },
            new Hizmet { Id = 4, Ad = "Diş Temizliği", SureDakika = 60, Ucret = 2500 },
            new Hizmet { Id = 5, Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 900 },
            new Hizmet { Id = 6, Ad = "Dermatoloji Kontrolü", SureDakika = 30, Ucret = 1000, Aciklama = "Deri ve tüy hastalıkları" });

        modelBuilder.Entity<Veteriner>().HasData(
            new Veteriner { Id = 1, AdSoyad = "Dr. Ayşe Yılmaz", Uzmanlik = "Küçük Hayvan, Cerrahi" },
            new Veteriner { Id = 2, AdSoyad = "Dr. Mehmet Kaya", Uzmanlik = "Küçük Hayvan, Diş" },
            new Veteriner { Id = 3, AdSoyad = "Dr. Zeynep Demir", Uzmanlik = "Egzotik Hayvan, Dermatoloji" });

        // Her hekim hafta içi (Pazartesi-Cuma) çalışıyor; saatleri farklı.
        var musaitlikler = new List<Musaitlik>();
        int id = 1;
        for (var gun = DayOfWeek.Monday; gun <= DayOfWeek.Friday; gun++)
        {
            musaitlikler.Add(new Musaitlik { Id = id++, VeterinerId = 1, Gun = gun, BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(17, 0) });
            musaitlikler.Add(new Musaitlik { Id = id++, VeterinerId = 2, Gun = gun, BaslangicSaati = new TimeOnly(10, 0), BitisSaati = new TimeOnly(18, 0) });
            musaitlikler.Add(new Musaitlik { Id = id++, VeterinerId = 3, Gun = gun, BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(13, 0) });
        }
        modelBuilder.Entity<Musaitlik>().HasData(musaitlikler);
    }
}
