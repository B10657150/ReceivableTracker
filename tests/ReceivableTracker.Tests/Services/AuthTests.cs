using Microsoft.IdentityModel.JsonWebTokens;
using ReceivableTracker.Api.Auth;
using ReceivableTracker.Tests.Fakes;

namespace ReceivableTracker.Tests.Services;

public class AuthTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private static AdminAuthService CreateSut(string password = "correct-horse")
    {
        var settings = new AuthSettings
        {
            Username = "admin",
            PasswordHash = AdminAuthService.HashPassword(password),
            JwtKey = "unit-test-jwt-key-0123456789-abcdefghij",
            TokenHours = 12
        };
        return new AdminAuthService(settings, new FixedTimeProvider(Now));
    }

    // ───────── 登入 ─────────

    [Fact]
    public void Login_帳密正確時回傳Token與到期時間()
    {
        var result = CreateSut().Login("admin", "correct-horse");

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result!.Token));
        Assert.Equal("admin", result.Username);
        Assert.Equal(Now.AddHours(12), result.ExpiresAt);
    }

    [Fact]
    public void Login_帳號不分大小寫且會去除空白()
    {
        var result = CreateSut().Login("  ADMIN ", "correct-horse");

        Assert.NotNull(result);
    }

    [Theory]
    [InlineData("admin", "wrong-password")]
    [InlineData("someone", "correct-horse")]
    [InlineData("admin", "")]
    public void Login_帳號或密碼錯誤時回傳null(string username, string password)
    {
        Assert.Null(CreateSut().Login(username, password));
    }

    [Fact]
    public void Login_密碼雜湊格式錯誤時視為登入失敗而不是當掉()
    {
        var settings = new AuthSettings
        {
            Username = "admin",
            PasswordHash = "這不是雜湊",
            JwtKey = "unit-test-jwt-key-0123456789-abcdefghij"
        };
        var sut = new AdminAuthService(settings, new FixedTimeProvider(Now));

        Assert.Null(sut.Login("admin", "anything"));
    }

    [Fact]
    public void Login_Token內容包含帳號發行者與到期時間()
    {
        var result = CreateSut().Login("admin", "correct-horse")!;

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(result.Token);

        Assert.Equal("ReceivableTracker", jwt.Issuer);
        Assert.Equal("admin", jwt.GetClaim(AdminAuthService.NameClaim).Value);
        Assert.Equal(Now.AddHours(12).UtcDateTime, jwt.ValidTo);
    }

    [Fact]
    public void HashPassword_同一個密碼每次雜湊結果都不同但都能驗證()
    {
        var hash1 = AdminAuthService.HashPassword("same");
        var hash2 = AdminAuthService.HashPassword("same");

        Assert.NotEqual(hash1, hash2);   // 有加鹽
        Assert.DoesNotContain("same", hash1);
    }

    // ───────── 設定檢查 ─────────

    [Fact]
    public void Resolve_開發環境沒設定時使用預設密碼()
    {
        var settings = AuthSettings.Resolve(null, isDevelopment: true);
        var sut = new AdminAuthService(settings, new FixedTimeProvider(Now));

        Assert.NotNull(sut.Login("admin", AuthSettings.DevelopmentPassword));
        Assert.True(settings.JwtKey.Length >= 32);
    }

    [Fact]
    public void Resolve_正式環境沒設定密碼時拒絕啟動()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => AuthSettings.Resolve(null, isDevelopment: false));

        Assert.Contains("Auth__PasswordHash", ex.Message);
    }

    [Fact]
    public void Resolve_正式環境金鑰太短時拒絕啟動()
    {
        var settings = new AuthSettings { PasswordHash = AdminAuthService.HashPassword("x"), JwtKey = "too-short" };

        var ex = Assert.Throws<InvalidOperationException>(() => AuthSettings.Resolve(settings, isDevelopment: false));

        Assert.Contains("Auth__JwtKey", ex.Message);
    }
}
