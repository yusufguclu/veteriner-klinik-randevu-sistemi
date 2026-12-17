using VeterinerKlinik.Models;

namespace VeterinerKlinik.Dtos;

// Entity -> DTO dönüşümleri. AutoMapper gibi bir kütüphane yerine ELLE yazıyoruz:
// hangi alanın dışarı çıktığı tek bakışta görülüyor (sunumda açıklaması kolay).
// "this Hizmet h" -> extension method (Gün 6'daki Metin() gibi): hizmet.ToDto() diye çağrılır.
public static class DtoCevirici
{
    public static HizmetDto ToDto(this Hizmet h) =>
        new(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret);

    // Hekimin Hizmetler listesi Include ile yüklenmiş olmalı (yoksa boş liste döner).
    // DİKKAT: KullaniciId (giriş hesabı) bilerek DTO'ya konmadı.
    public static HekimDto ToDto(this Veteriner v) =>
        new(v.Id, v.AdSoyad, v.Uzmanlik, v.Telefon, v.Hizmetler.Select(h => h.Ad).OrderBy(a => a).ToList());

    // SahipId ve FotografYolu bilerek dışarıda bırakıldı.
    public static EvcilHayvanDto ToDto(this EvcilHayvan h) =>
        new(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.YasMetni(), h.Kilo);

    public static AsiDto ToDto(this AsiKaydi a) =>
        new(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi);

    // Randevunun EvcilHayvan, Veteriner ve Hizmet ilişkileri Include ile yüklenmiş olmalı.
    public static RandevuDto ToDto(this Randevu r) =>
        new(r.Id, r.BaslangicZamani, r.BitisZamani, r.SureDakika, r.Ucret,
            r.Durum.ToString(), r.Durum.Metin(),
            r.EvcilHayvanId, r.EvcilHayvan.Ad,
            r.VeterinerId, r.Veteriner.AdSoyad,
            r.HizmetId, r.Hizmet.Ad,
            r.MuayeneNotu);
}
