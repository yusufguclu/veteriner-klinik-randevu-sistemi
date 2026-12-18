using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.ViewModels;

// Evcil hayvan Ekle/Düzenle formu.
// NEDEN entity (EvcilHayvan) yerine ViewModel?
//  1) Entity'de SahipId var. Formu entity'ye bağlasaydık biri gizli bir "SahipId" alanı
//     ekleyip hayvanı başkasının üzerine yazabilirdi (over-posting). Burada o alan YOK.
//  2) Fotoğraf bir DOSYA (IFormFile); veritabanında ise sadece yolu (string) saklanıyor.
//  3) Tarih ve kilo "nullable" (?): yeni formda kutular boş gelsin, 01.01.0001 yazmasın.
//     [Required] ise boş bırakılmalarını engeller.
public class EvcilHayvanFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.01, 200, ErrorMessage = "Kilo 0,01 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? Kilo { get; set; }

    // IFormFile: formdan yüklenen dosya (adı, boyutu, içeriği). İsteğe bağlı.
    [Display(Name = "Fotoğraf")]
    public IFormFile? Fotograf { get; set; }

    // Düzenlemede mevcut fotoğrafı göstermek için (formdan GERİ okunmaz, sadece gösterim).
    public string? MevcutFotografYolu { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool FotografiKaldir { get; set; }

    // Formda seçilebilecek türler (açılır liste). Sabit liste; ayrı bir tablo gerekmedi.
    public static readonly string[] Turler = ["Kedi", "Köpek", "Kuş", "Tavşan", "Hamster", "Balık", "Sürüngen", "Diğer"];
}
