namespace VeterinerKlinik.Models;

// Enum değerlerinin ekranda Türkçe ve renkli görünmesi için küçük yardımcılar.
// "this RandevuDurumu durum" -> EXTENSION METHOD (genişletme metodu):
// enum'un içine kod yazamayız, ama bu sayede view'da  r.Durum.Metin()  diye çağırabiliyoruz.
public static class RandevuDurumuMetinleri
{
    public static string Metin(this RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Onay bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        RandevuDurumu.IptalEdildi => "İptal edildi",
        _ => durum.ToString()
    };

    // Bootstrap rozet renkleri
    public static string RozetSinifi(this RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "text-bg-warning",
        RandevuDurumu.Onaylandi => "text-bg-success",
        RandevuDurumu.Reddedildi => "text-bg-danger",
        RandevuDurumu.Tamamlandi => "text-bg-primary",
        _ => "text-bg-secondary"
    };
}
