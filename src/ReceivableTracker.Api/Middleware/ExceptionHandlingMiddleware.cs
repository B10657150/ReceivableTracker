using Microsoft.AspNetCore.Mvc;
using ReceivableTracker.Api.Exceptions;

namespace ReceivableTracker.Api.Middleware;

/// <summary>
/// 統一把例外轉成 ProblemDetails 格式的錯誤回應，
/// 這樣 Controller 就不用每個地方都寫 try/catch。
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (NotFoundException ex)
        {
            await WriteProblemAsync(context, StatusCodes.Status404NotFound, "找不到資料", ex.Message);
        }
        catch (BusinessRuleException ex)
        {
            await WriteProblemAsync(context, StatusCodes.Status400BadRequest, "操作不允許", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "未預期的錯誤");
            await WriteProblemAsync(context, StatusCodes.Status500InternalServerError, "系統錯誤", "發生未預期的錯誤，請稍後再試。");
        }
    }

    private static Task WriteProblemAsync(HttpContext context, int status, string title, string detail)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail
        });
    }
}
