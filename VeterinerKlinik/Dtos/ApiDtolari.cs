using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Dtos;

// =====================================================================
// DTO (Data Transfer Object = Veri Taşıma Nesnesi)
// REST API cevaplarında entity (Models/...) yerine bu sınıfları döndürüyoruz. NEDEN?
//   1) GÜVENLİK: Entity'yi olduğu gibi JSON'a çevirseydik ilişkiler üzerinden fazlası sızardı.
//      Örn. Randevu -> EvcilHayvan -> Sahip (Kullanici) -> PasswordHash, Email, SecurityStamp...
//   2) DÖNGÜ: Veteriner -> Randevular -> Veteriner -> ... JSON çevirici sonsuz döngüye girerdi.
//   3) SÖZLEŞME: API'yi kullanan taraf sabit bir şekil görür; veritabanında bir sütun eklesek
//      bile API cevabı kendiliğinden değişmez.
//
// "record" = sadece veri taşıyan, kısa yazılan sınıf. Parantez içindeki her parametre
// bir özellik (property) olur:  new HizmetDto(1, "Muayene", ...)  ->  dto.Ad == "Muayene"
// =====================================================================

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret);

public record HekimDto(int Id, string AdSoyad, string Uzmanlik, string? Telefon, List<string> Hizmetler);

// "Belirli bir tarihte, seçilen hizmet için uygun hekimler": hekim + o gün boş olan başlangıç saatleri.
public record UygunHekimDto(int HekimId, string AdSoyad, string Uzmanlik, List<string> Saatler);

public record EvcilHayvanDto(int Id, string Ad, string Tur, string? Irk, DateOnly DogumTarihi, string Yas, decimal Kilo);

public record AsiDto(int Id, string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi);

// Yaklaşan ya da gecikmiş bir doz. KalanGun negatifse doz tarihi geçmiş demektir.
public record AsiDozuDto(string AsiAdi, DateOnly DozTarihi, int KalanGun);

// Bir hayvanın aşı geçmişi + yaklaşan ve geciken dozları (Gün 9'da MCP "asi_takvimi" aracı da bunu kullanacak).
public record AsiTakvimiDto(int HayvanId, string HayvanAdi, List<AsiDto> Gecmis, List<AsiDozuDto> Yaklasan, List<AsiDozuDto> Geciken);

public record RandevuDto(
    int Id,
    DateTime BaslangicZamani,
    DateTime BitisZamani,
    int SureDakika,
    decimal Ucret,
    string Durum,          // makinenin okuyacağı değer: "Bekliyor", "Onaylandi"...
    string DurumMetni,     // insanın okuyacağı değer: "Onay bekliyor", "Onaylandı"...
    int HayvanId,
    string HayvanAdi,
    int HekimId,
    string HekimAdi,
    int HizmetId,
    string HizmetAdi,
    string? MuayeneNotu);

// "Hizmet türüne göre randevu sayısı ve ciro" raporunun bir satırı.
public record HizmetCiroDto(int HizmetId, string HizmetAdi, int ToplamRandevu, int TamamlananRandevu, int IptalVeyaRed, decimal Ciro);

// Hata cevaplarının ortak şekli: { "hata": "..." }
public record HataDto(string Hata);

// ---------------------------------------------------------------------
// GİRDİ DTO'su: POST /api/randevular isteğinin gövdesi (JSON).
// Entity'yi (Randevu) doğrudan almıyoruz; yoksa istemci Durum="Onaylandi" veya Ucret=0
// gönderip kuralları atlayabilirdi (over-posting, Gün 3'teki ViewModel mantığının aynısı).
// [ApiController] bu kuralları otomatik kontrol eder; uymazsa action hiç çalışmaz, 400 döner.
// ---------------------------------------------------------------------
public class RandevuOlusturDto
{
    [Required(ErrorMessage = "EvcilHayvanId zorunludur.")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "HizmetId zorunludur.")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "VeterinerId zorunludur.")]
    public int? VeterinerId { get; set; }

    // Örn: "2026-12-21T10:30:00"
    [Required(ErrorMessage = "BaslangicZamani zorunludur.")]
    public DateTime? BaslangicZamani { get; set; }
}
