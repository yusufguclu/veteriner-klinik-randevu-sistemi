namespace VeterinerKlinik.Services;

// Servis metodlarının "başarılı mı, değilse neden?" cevabını taşıyan küçük sınıf.
// NEDEN exception fırlatmıyoruz? "Randevusu olan hizmet silinemez" bir PROGRAM HATASI değil,
// beklenen bir iş kuralı sonucudur. Bunu normal bir dönüş değeriyle bildirmek daha okunaklı.
// Aynı sınıfı Gün 6'da randevu çakışma nedenini döndürmek için de kullanacağız.
public class IslemSonucu
{
    public bool Basarili { get; }
    public string? Hata { get; }

    private IslemSonucu(bool basarili, string? hata)
    {
        Basarili = basarili;
        Hata = hata;
    }

    public static IslemSonucu Tamam() => new(true, null);
    public static IslemSonucu Basarisiz(string hata) => new(false, hata);
}
