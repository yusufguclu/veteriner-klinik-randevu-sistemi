using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.ViewModels;

// Aşı kaydı Ekle/Düzenle formu.
public class AsiKaydiFormViewModel
{
    public int Id { get; set; }

    // Gizli alan (hidden input). Kullanıcı bunu DEĞİŞTİREBİLİR!
    // Bu yüzden servis, bu id'nin gerçekten giriş yapan kullanıcının hayvanı olduğunu kontrol eder.
    public int EvcilHayvanId { get; set; }

    // Sadece başlıkta göstermek için ("Pamuk için aşı ekle"). Formdan okunmaz.
    public string? HayvanAdi { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly? YapildigiTarih { get; set; }

    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    // Formda öneri olarak çıkan yaygın aşılar (datalist). Kullanıcı listede olmayanı da yazabilir.
    public static readonly string[] YayginAsilar = ["Karma Aşı", "Kuduz", "Lösemi (FeLV)", "Bronşin", "Lyme", "İç Parazit", "Dış Parazit"];
}
