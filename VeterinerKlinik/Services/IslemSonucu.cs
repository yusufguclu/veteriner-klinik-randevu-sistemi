namespace VeterinerKlinik.Services;

// Servis metodlarının "başarılı mı, değilse neden?" cevabını taşıyan küçük sınıf.
// NEDEN exception fırlatmıyoruz? "Randevusu olan hizmet silinemez" bir PROGRAM HATASI değil,
// beklenen bir iş kuralı sonucudur. Bunu normal bir dönüş değeriyle bildirmek daha okunaklı.
// Aynı sınıfı Gün 6'da randevu çakışma nedenini döndürmek için de kullanacağız.
public class IslemSonucu
{
    public bool Basarili { get; }
    public string? Hata { get; }

    // Hata "kayıt yok / sana ait değil" türündeyse true. Controller buna bakıp 404 döner;
    // diğer hatalarda (ör. "tarih gelecekte olamaz") formu mesajla tekrar gösterir.
    // Gün 8'de REST API de aynı ayrımı kullanacak: KayitYok -> 404, diğerleri -> 400.
    public bool KayitYok { get; }

    private IslemSonucu(bool basarili, string? hata, bool kayitYok = false)
    {
        Basarili = basarili;
        Hata = hata;
        KayitYok = kayitYok;
    }

    public static IslemSonucu Tamam() => new(true, null);
    public static IslemSonucu Basarisiz(string hata) => new(false, hata);
    public static IslemSonucu Bulunamadi(string hata) => new(false, hata, kayitYok: true);
}
