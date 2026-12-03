namespace VeterinerKlinik.Models;

// Rol adlarını tek yerde sabit (const) olarak tutuyoruz.
// Kodun her yerinde "Admin" yazmak yerine Roller.Admin yazarız:
// yazım hatası yaparsak (Roller.Admn) derleyici hemen uyarır.
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";   // Hayvan sahibi
}
