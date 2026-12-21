using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ReceivableTracker.Api.Auth;

public record LoginResult(string Token, DateTimeOffset ExpiresAt, string Username);

public interface IAuthService
{
    /// <summary>帳號密碼正確就回傳 Token，錯誤回傳 null（不透露是帳號錯還是密碼錯）</summary>
    LoginResult? Login(string username, string password);
}

/// <summary>
/// 單一管理者登入：帳號密碼比對設定檔，成功就發一張 JWT。
/// 密碼雜湊沿用 ASP.NET Core Identity 的 PasswordHasher（PBKDF2，內建在框架裡，不用另裝套件）。
/// </summary>
public class AdminAuthService : IAuthService
{
    /// <summary>JWT 裡放帳號的欄位名稱</summary>
    public const string NameClaim = "name";

    private static readonly PasswordHasher<string> Hasher = new();

    private readonly AuthSettings _settings;
    private readonly TimeProvider _timeProvider;

    public AdminAuthService(AuthSettings settings, TimeProvider timeProvider)
    {
        _settings = settings;
        _timeProvider = timeProvider;
    }

    public static string HashPassword(string password) =>
        Hasher.HashPassword("admin", password);

    public static TokenValidationParameters CreateValidationParameters(AuthSettings settings) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = settings.Issuer,
        ValidateAudience = false,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = SigningKey(settings),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(1),
        NameClaimType = NameClaim
    };

    public LoginResult? Login(string username, string password)
    {
        if (!string.Equals(username?.Trim(), _settings.Username, StringComparison.OrdinalIgnoreCase))
            return null;

        if (!VerifyPassword(password ?? string.Empty))
            return null;

        var now = _timeProvider.GetUtcNow();
        var expiresAt = now.AddHours(_settings.TokenHours);

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _settings.Issuer,
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(NameClaim, _settings.Username),
                new Claim("role", "Admin")
            }),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(SigningKey(_settings), SecurityAlgorithms.HmacSha256)
        });

        return new LoginResult(token, expiresAt, _settings.Username);
    }

    private bool VerifyPassword(string password)
    {
        try
        {
            return Hasher.VerifyHashedPassword(_settings.Username, _settings.PasswordHash, password)
                   != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            // 設定的雜湊格式錯誤（例如貼錯字串），一律視為登入失敗
            return false;
        }
    }

    private static SymmetricSecurityKey SigningKey(AuthSettings settings) =>
        new(Encoding.UTF8.GetBytes(settings.JwtKey));
}
