namespace VeterinerKlinik.Models;

// enum: sabit seçeneklerden oluşan bir tip. Veritabanında sayı (int) olarak saklanır:
// Bekliyor = 0, Onaylandi = 1 ...  "Durum" alanına rastgele bir metin yazılmasını engeller.
//
// Randevunun yaşam döngüsü:
//   Bekliyor ──(hekim/admin onaylar)──> Onaylandi ──(muayene yapıldı)──> Tamamlandi
//      └──────(hekim/admin reddeder)──> Reddedildi
//   Bekliyor / Onaylandi ──(sahip vazgeçer)──> IptalEdildi
public enum RandevuDurumu
{
    Bekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    Tamamlandi = 3,
    IptalEdildi = 4
}
