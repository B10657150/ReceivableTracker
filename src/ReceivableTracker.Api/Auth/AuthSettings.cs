namespace ReceivableTracker.Api.Auth;

/// <summary>
/// 單一管理者帳號的設定（appsettings 的 "Auth" 區段，或環境變數 Auth__Username 等）。
///
/// 密碼不存明碼，只存雜湊：
///   dotnet run -- --hash-password 你的密碼
/// 把印出來的字串設成 Auth__PasswordHash。
/// </summary>
public class AuthSettings
{
    public string Username { get; set; } = "admin";

    /// <summary>密碼雜湊（ASP.NET Core Identity 的 PBKDF2 格式）</summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>簽 JWT 用的金鑰，至少 32 個字元，正式環境一定要換成隨機字串</summary>
    public string JwtKey { get; set; } = string.Empty;

    public string Issuer { get; set; } = "ReceivableTracker";

    /// <summary>登入後多久要重新登入</summary>
    public int TokenHours { get; set; } = 12;

    /// <summary>開發環境沒設定時的預設密碼（正式環境不會用到）</summary>
    public const string DevelopmentPassword = "admin123";

    private const string DevelopmentJwtKey = "development-only-jwt-key-do-not-use-in-production";

    /// <summary>
    /// 檢查設定：開發環境缺什麼就補預設值，方便直接跑起來；
    /// 正式環境缺密碼或金鑰就直接啟動失敗，避免不小心用預設密碼上線。
    /// </summary>
    public static AuthSettings Resolve(AuthSettings? settings, bool isDevelopment)
    {
        var s = settings ?? new AuthSettings();

        if (string.IsNullOrWhiteSpace(s.PasswordHash))
        {
            if (!isDevelopment)
                throw new InvalidOperationException(
                    "尚未設定管理者密碼。請執行 dotnet run -- --hash-password 你的密碼，把結果設成環境變數 Auth__PasswordHash。");

            s.PasswordHash = AdminAuthService.HashPassword(DevelopmentPassword);
        }

        if (string.IsNullOrWhiteSpace(s.JwtKey) || s.JwtKey.Length < 32)
        {
            if (!isDevelopment)
                throw new InvalidOperationException("環境變數 Auth__JwtKey 未設定或少於 32 個字元。");

            s.JwtKey = DevelopmentJwtKey;
        }

        if (s.TokenHours <= 0)
            s.TokenHours = 12;

        return s;
    }
}
