using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components;
using ReceivableTracker.Web.Models;

namespace ReceivableTracker.Web.Services;

/// <summary>
/// 所有 API 呼叫集中在這裡，頁面只要注入 ApiClient 就能用。
/// 失敗時統一丟出 ApiException，訊息直接取自後端的 ProblemDetails。
/// 每個請求都會自動帶上登入的 Token；API 回 401 就登出並跳到登入頁。
/// </summary>
public class ApiClient
{
    private readonly HttpClient _http;
    private readonly AuthService _auth;
    private readonly NavigationManager _nav;

    // 和後端一致：camelCase、enum 用字串
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public ApiClient(HttpClient http, AuthService auth, NavigationManager nav)
    {
        _http = http;
        _auth = auth;
        _nav = nav;
    }

    // ───────── 客戶 ─────────

    public Task<List<CustomerDto>> GetCustomersAsync(string? keyword = null) =>
        GetAsync<List<CustomerDto>>("api/customers" + Query(("keyword", keyword)));

    public Task<CustomerDto> CreateCustomerAsync(SaveCustomerRequest request) =>
        SendAsync<CustomerDto>(HttpMethod.Post, "api/customers", request);

    public Task<CustomerDto> UpdateCustomerAsync(int id, SaveCustomerRequest request) =>
        SendAsync<CustomerDto>(HttpMethod.Put, $"api/customers/{id}", request);

    public Task DeleteCustomerAsync(int id) =>
        SendAsync(HttpMethod.Delete, $"api/customers/{id}");

    // ───────── 請款單 ─────────

    public Task<List<InvoiceSummaryDto>> GetInvoicesAsync(
        InvoiceStatus? status = null,
        PaymentStatus? paymentStatus = null,
        bool? overdue = null,
        int? customerId = null) =>
        GetAsync<List<InvoiceSummaryDto>>("api/invoices" + Query(
            ("status", status),
            ("paymentStatus", paymentStatus),
            ("overdue", overdue),
            ("customerId", customerId)));

    public Task<InvoiceDto> GetInvoiceAsync(int id) =>
        GetAsync<InvoiceDto>($"api/invoices/{id}");

    public Task<InvoiceDto> CreateInvoiceAsync(SaveInvoiceRequest request) =>
        SendAsync<InvoiceDto>(HttpMethod.Post, "api/invoices", request);

    public Task<InvoiceDto> UpdateInvoiceAsync(int id, SaveInvoiceRequest request) =>
        SendAsync<InvoiceDto>(HttpMethod.Put, $"api/invoices/{id}", request);

    public Task<InvoiceDto> IssueInvoiceAsync(int id) =>
        SendAsync<InvoiceDto>(HttpMethod.Post, $"api/invoices/{id}/issue");

    public Task<InvoiceDto> VoidInvoiceAsync(int id) =>
        SendAsync<InvoiceDto>(HttpMethod.Post, $"api/invoices/{id}/void");

    public Task DeleteInvoiceAsync(int id) =>
        SendAsync(HttpMethod.Delete, $"api/invoices/{id}");

    // ───────── 報價單 ─────────

    public Task<List<QuoteSummaryDto>> GetQuotesAsync(QuoteStatus? status = null, int? customerId = null) =>
        GetAsync<List<QuoteSummaryDto>>("api/quotes" + Query(("status", status), ("customerId", customerId)));

    public Task<QuoteDto> GetQuoteAsync(int id) =>
        GetAsync<QuoteDto>($"api/quotes/{id}");

    public Task<QuoteDto> CreateQuoteAsync(SaveQuoteRequest request) =>
        SendAsync<QuoteDto>(HttpMethod.Post, "api/quotes", request);

    public Task<QuoteDto> UpdateQuoteAsync(int id, SaveQuoteRequest request) =>
        SendAsync<QuoteDto>(HttpMethod.Put, $"api/quotes/{id}", request);

    public Task DeleteQuoteAsync(int id) =>
        SendAsync(HttpMethod.Delete, $"api/quotes/{id}");

    public Task<QuoteDto> SendQuoteAsync(int id) =>
        SendAsync<QuoteDto>(HttpMethod.Post, $"api/quotes/{id}/send");

    public Task<QuoteDto> AcceptQuoteAsync(int id) =>
        SendAsync<QuoteDto>(HttpMethod.Post, $"api/quotes/{id}/accept");

    public Task<QuoteDto> RejectQuoteAsync(int id) =>
        SendAsync<QuoteDto>(HttpMethod.Post, $"api/quotes/{id}/reject");

    /// <summary>轉成請款單，回傳新的請款單</summary>
    public Task<InvoiceDto> ConvertQuoteAsync(int id) =>
        SendAsync<InvoiceDto>(HttpMethod.Post, $"api/quotes/{id}/convert");

    // ───────── PDF ─────────

    /// <summary>
    /// PDF 的完整網址，給 &lt;a href target="_blank"&gt; 直接開新分頁預覽。
    /// 開新分頁沒辦法帶 Header，所以把 Token 放在網址上（後端只有 PDF 網址接受這種方式）。
    /// </summary>
    public string QuotePdfUrl(int id) => PdfUrl($"api/quotes/{id}/pdf");

    public string InvoicePdfUrl(int id) => PdfUrl($"api/invoices/{id}/pdf");

    private string PdfUrl(string path) =>
        new Uri(_http.BaseAddress!, $"{path}?access_token={Uri.EscapeDataString(_auth.Token ?? string.Empty)}").ToString();

    // ───────── 收款 ─────────

    public Task<InvoiceDto> AddPaymentAsync(int invoiceId, AddPaymentRequest request) =>
        SendAsync<InvoiceDto>(HttpMethod.Post, $"api/invoices/{invoiceId}/payments", request);

    public Task DeletePaymentAsync(int paymentId) =>
        SendAsync(HttpMethod.Delete, $"api/payments/{paymentId}");

    // ───────── 報表 ─────────

    public Task<ReceivableSummaryDto> GetSummaryAsync(int dueSoonDays = 7) =>
        GetAsync<ReceivableSummaryDto>("api/receivables/summary" + Query(("dueSoonDays", dueSoonDays)));

    public Task<List<InvoiceSummaryDto>> GetUpcomingAsync(int days = 7) =>
        GetAsync<List<InvoiceSummaryDto>>("api/receivables/upcoming" + Query(("days", days)));

    public Task<AgingReportDto> GetAgingAsync(DateOnly? asOf = null) =>
        GetAsync<AgingReportDto>("api/receivables/aging" + Query(("asOf", asOf)));

    public Task<CustomerStatementDto> GetStatementAsync(int customerId, int year, int month) =>
        GetAsync<CustomerStatementDto>($"api/customers/{customerId}/statement" + Query(("year", year), ("month", month)));

    // ───────── 共用 ─────────

    private async Task<T> GetAsync<T>(string url)
    {
        using var response = await SendCoreAsync(HttpMethod.Get, url, body: null);
        return await ReadAsync<T>(response);
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string url, object? body = null)
    {
        using var response = await SendCoreAsync(method, url, body);
        return await ReadAsync<T>(response);
    }

    private async Task SendAsync(HttpMethod method, string url, object? body = null)
    {
        using var response = await SendCoreAsync(method, url, body);
        await EnsureSuccessAsync(response);
    }

    private async Task<HttpResponseMessage> SendCoreAsync(HttpMethod method, string url, object? body)
    {
        using var request = new HttpRequestMessage(method, url);

        await _auth.EnsureLoadedAsync();
        if (_auth.Token is { } token)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        if (body is not null)
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);

        try
        {
            return await _http.SendAsync(request);
        }
        catch (HttpRequestException)
        {
            throw new ApiException(0, $"無法連線到 API（{_http.BaseAddress}），請確認 API 已經啟動。");
        }
    }

    private async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        await EnsureSuccessAsync(response);
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    /// <summary>失敗時把後端的錯誤訊息取出來，轉成 ApiException</summary>
    private async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;

        // 沒登入或 Token 過期：登出並跳到登入頁，登入後回到原本的頁面
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            await _auth.LogoutAsync();
            var returnUrl = Uri.EscapeDataString(_nav.ToBaseRelativePath(_nav.Uri));
            _nav.NavigateTo($"login?returnUrl={returnUrl}");
            throw new ApiException(401, "登入已過期，請重新登入。");
        }

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
            throw new ApiException(429, "操作太頻繁，請稍後再試。");

        var message = $"伺服器回應錯誤（{(int)response.StatusCode}）。";

        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ApiProblem>(Json);
            if (problem?.Errors is { Count: > 0 })
                message = string.Join("；", problem.Errors.SelectMany(e => e.Value));   // 欄位驗證錯誤
            else if (!string.IsNullOrWhiteSpace(problem?.Detail))
                message = problem.Detail;
            else if (!string.IsNullOrWhiteSpace(problem?.Title))
                message = problem.Title;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            // 回應不是 JSON，就用預設訊息
        }

        throw new ApiException((int)response.StatusCode, message);
    }

    /// <summary>組查詢字串，值是 null 的參數會略過</summary>
    private static string Query(params (string Key, object? Value)[] parameters)
    {
        var parts = parameters
            .Where(p => p.Value is not null)
            .Select(p => $"{p.Key}={Uri.EscapeDataString(Format(p.Value!))}")
            .Where(p => !p.EndsWith('='))
            .ToList();

        return parts.Count == 0 ? string.Empty : "?" + string.Join("&", parts);
    }

    private static string Format(object value) => value switch
    {
        DateOnly d => d.ToString("yyyy-MM-dd"),
        bool b => b ? "true" : "false",
        _ => value.ToString() ?? string.Empty
    };
}
