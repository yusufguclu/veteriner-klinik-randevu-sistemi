using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace VeterinerKlinik.Services;

// =====================================================================
// MCP ERİŞİM ANAHTARI (Gün 9) = JWT (JSON Web Token)
//
// NEDEN çerez değil de token? MCP istemcisi (Claude Desktop, VS Code, MCP Inspector) bir tarayıcı
// değildir; sitemizin giriş çerezine sahip olamaz. Onun yerine her isteğe şu başlığı ekler:
//     Authorization: Bearer eyJhbGciOi...
//
// JWT üç parçadır:  BAŞLIK . İÇERİK (claim'ler) . İMZA
//   - İçerik: "sub" (kullanıcı Id'si), "email", "role", son geçerlilik zamanı ("exp")...
//   - İmza: içerik + sunucudaki GİZLİ ANAHTAR ile HMAC-SHA256 hesaplanır.
// İçerik şifreli DEĞİLDİR (base64; jwt.io'da okunabilir) ama DEĞİŞTİRİLEMEZ: "sub"u başka bir
// kullanıcının Id'si yapan biri imzayı yeniden hesaplayamaz (anahtarı bilmiyor) -> token reddedilir.
// Bu yüzden MCP araçlarında kullanıcı Id'sini token'dan alırız; araç parametresi olarak ASLA almayız.
//
// Gizli anahtar repoya girmez: "dotnet user-secrets set Jwt:Anahtar ..." (bkz. Program.cs).
// =====================================================================
public class TokenService
{
    // Token'ı kimin ürettiği (issuer) ve kimin için üretildiği (audience).
    // Doğrularken bu ikisi de kontrol edilir: başka bir uygulamanın token'ı burada geçmez.
    public const string Yayinci = "VeterinerKlinik";
    public const string Hedef = "VeterinerKlinik.Mcp";
    public static readonly TimeSpan Omur = TimeSpan.FromDays(7);

    private readonly SymmetricSecurityKey _anahtar;

    public TokenService(SymmetricSecurityKey anahtar) => _anahtar = anahtar;

    // Giriş yapmış üye için imzalı bir token üretir. Token VERİTABANINA KAYDEDİLMEZ:
    // sunucu her istekte imzayı ve süreyi kontrol eder, o kadar ("stateless" kimlik doğrulama).
    public (string Token, DateTime GecerlilikSonu) Olustur(string kullaniciId, string email, IEnumerable<string> roller)
    {
        var claimler = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, kullaniciId),   // "sub" -> doğrularken ClaimTypes.NameIdentifier olur
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())   // token'ın kendi benzersiz kimliği
        };
        claimler.AddRange(roller.Select(r => new Claim("role", r)));     // "role" -> ClaimTypes.Role olur

        var bitis = DateTime.UtcNow.Add(Omur);
        var tanim = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claimler),
            Issuer = Yayinci,
            Audience = Hedef,
            Expires = bitis,
            SigningCredentials = new SigningCredentials(_anahtar, SecurityAlgorithms.HmacSha256)
        };
        return (new JsonWebTokenHandler().CreateToken(tanim), bitis.ToLocalTime());
    }
}
