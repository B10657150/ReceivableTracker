using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ReceivableTracker.Api.Auth;

namespace ReceivableTracker.Api.Controllers;

public class LoginRequest
{
    [Required(ErrorMessage = "請輸入帳號")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "請輸入密碼")]
    public string Password { get; set; } = string.Empty;
}

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth)
    {
        _auth = auth;
    }

    /// <summary>登入，成功回傳 JWT。同一個 IP 每分鐘最多試 5 次</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public ActionResult<LoginResult> Login(LoginRequest request)
    {
        var result = _auth.Login(request.Username, request.Password);

        if (result is null)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "登入失敗",
                Detail = "帳號或密碼錯誤。"
            });
        }

        return Ok(result);
    }

    /// <summary>確認目前的 Token 是否有效</summary>
    [HttpGet("me")]
    public IActionResult Me() => Ok(new { username = User.Identity?.Name });
}
