namespace ReceivableTracker.Web.Services;

/// <summary>呼叫 API 失敗時丟出，Message 是可以直接顯示給使用者看的中文訊息</summary>
public class ApiException : Exception
{
    /// <summary>HTTP 狀態碼；0 表示連不到 API</summary>
    public int StatusCode { get; }

    public ApiException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }
}
