using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinik.Models;

// Projenin merkezi tablosu: hangi hayvan, hangi hekime, hangi hizmet için, ne zaman geliyor?
public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    public int VeterinerId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;

    public int HizmetId { get; set; }
    public Hizmet Hizmet { get; set; } = null!;

    [Display(Name = "Randevu Zamanı")]
    public DateTime BaslangicZamani { get; set; }

    // NEDEN süre ve ücret hem Hizmet'te hem burada var?
    // Hizmetin fiyatı/süresi ileride değişebilir. Geçmiş randevu, ALINDIĞI ANDAKİ
    // değerleri korumalı; ciro raporu da bu sayede doğru çıkar. (Buna "snapshot" denir.)
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Precision(10, 2)]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    // Randevu tamamlanınca hekimin yazdığı not.
    [StringLength(2000)]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    [Display(Name = "Oluşturulma")]
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    // Hesaplanan alan: veritabanına kaydedilmez (sadece get var, set yok -> EF bunu sütun yapmaz).
    public DateTime BitisZamani => BaslangicZamani.AddMinutes(SureDakika);
}
