using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.JSInterop;

namespace ReceivableTracker.Web.Services;

public record AuthSession(string Token, DateTimeOffset ExpiresAt, string Username);

/// <summary>
/// 管理登入狀態：登入取得 Token，存在瀏覽器的 localStorage，重新整理頁面也不用重新登入。
/// Token 過期或 API 回 401 時，視為登出。
/// </summary>
public class AuthService
{
    private const string StorageKey = "receivable-tracker.auth";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly IJSRuntime _js;
    private AuthSession? _session;
    private bool _loaded;

    public AuthService(HttpClient http, IJSRuntime js)
    {
        _http = http;
        _js = js;
    }

    /// <summary>目前有效的 Token；快過期（剩不到 1 分鐘）就當作沒有</summary>
    public string? Token =>
        _session is { } s && s.ExpiresAt > DateTimeOffset.UtcNow.AddMinutes(1) ? s.Token : null;

    public string? Username => Token is null ? null : _session?.Username;

    public async Task<bool> IsLoggedInAsync()
    {
        await EnsureLoadedAsync();
        return Token is not null;
    }

    /// <summary>第一次用到時，從 localStorage 讀回上次的登入狀態</summary>
    public async Task EnsureLoadedAsync()
    {
        if (_loaded)
            return;

        _loaded = true;
        try
        {
            var json = await _js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            if (!string.IsNullOrEmpty(json))
                _session = JsonSerializer.Deserialize<AuthSession>(json, Json);
        }
        catch (Exception ex) when (ex is JSException or JsonException)
        {
            // 瀏覽器不允許 localStorage，或存的資料壞掉：當作沒登入
            _session = null;
        }
    }

    /// <summary>登入成功回傳 null；失敗回傳要顯示的錯誤訊息</summary>
    public async Task<string?> LoginAsync(string username, string password)
    {
        HttpResponseMessage response;
        try
        {
            response = await _http.PostAsJsonAsync("api/auth/login", new { username, password });
        }
        catch (HttpRequestException)
        {
            return $"無法連線到 API（{_http.BaseAddress}），請確認 API 已經啟動。";
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return "帳號或密碼錯誤。";

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return "嘗試次數太多，請一分鐘後再試。";

            if (!response.IsSuccessStatusCode)
                return $"登入失敗（{(int)response.StatusCode}）。";

            var session = await response.Content.ReadFromJsonAsync<AuthSession>(Json);
            if (session is null)
                return "登入失敗：伺服器回應格式不正確。";

            _session = session;
            _loaded = true;
            await SaveAsync();
            return null;
        }
    }

    public async Task LogoutAsync()
    {
        _session = null;
        try
        {
            await _js.InvokeVoidAsync("localStorage.removeItem", StorageKey);
        }
        catch (JSException)
        {
            // 清不掉也沒關係，記憶體裡已經登出了
        }
    }

    private async Task SaveAsync()
    {
        try
        {
            await _js.InvokeVoidAsync("localStorage.setItem", StorageKey, JsonSerializer.Serialize(_session, Json));
        }
        catch (JSException)
        {
            // 存不了就只在這個分頁有效，重新整理後要再登入
        }
    }
}
