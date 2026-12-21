using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using QuestPDF.Drawing;
using ReceivableTracker.Api.Auth;
using ReceivableTracker.Api.Data;
using ReceivableTracker.Api.Documents;
using ReceivableTracker.Api.Infrastructure;
using ReceivableTracker.Api.Middleware;
using ReceivableTracker.Api.Repositories;
using ReceivableTracker.Api.Services;

// ───────── 工具指令：產生管理者密碼雜湊 ─────────
//   dotnet run -- --hash-password 你的密碼
if (args.Length >= 2 && args[0] == "--hash-password")
{
    Console.WriteLine(AdminAuthService.HashPassword(args[1]));
    return;
}

// PDF：QuestPDF 社群授權（年營收 100 萬美元以下免費），字型只需註冊一次
// 不 using QuestPDF.Infrastructure，因為它也有一個 DocumentSettings，會和我們自己的撞名
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
FontManager.RegisterFontsFromDirectory(Path.Combine(AppContext.BaseDirectory, "Fonts"));

var builder = WebApplication.CreateBuilder(args);

// Render、Railway 會用 PORT 環境變數告訴程式要聽哪個 Port
if (Environment.GetEnvironmentVariable("PORT") is { Length: > 0 } port)
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// ───────── 資料庫 ─────────
// 雲端平台給的是 DATABASE_URL（postgres://...），本機用 appsettings 的 ConnectionStrings:Default
var connectionString = ConnectionStringHelper.Resolve(
    Environment.GetEnvironmentVariable("DATABASE_URL"),
    builder.Configuration.GetConnectionString("Default"));

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

// ───────── Repository / Service ─────────
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IQuoteRepository, QuoteRepository>();

builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IInvoiceService, InvoiceService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IQuoteService, QuoteService>();
builder.Services.AddScoped<IDocumentService, DocumentService>();

// PDF 上的公司資料與備註（appsettings.json 的 "Documents"）
builder.Services.Configure<DocumentSettings>(builder.Configuration.GetSection("Documents"));

// 示範資料產生器（dotnet run -- --seed）
builder.Services.AddScoped<DemoDataSeeder>();

// ───────── 時區 ─────────
// 「今天」一律用台北時間，部署到 UTC 的雲端主機也不會差一天；測試時換成 FixedTimeProvider
var timeZone = ZonedTimeProvider.FindTimeZone(builder.Configuration["App:TimeZone"] ?? "Asia/Taipei");
builder.Services.AddSingleton<TimeProvider>(new ZonedTimeProvider(timeZone));

// ───────── 登入（單一管理者 + JWT）─────────
var authSettings = AuthSettings.Resolve(
    builder.Configuration.GetSection("Auth").Get<AuthSettings>(),
    builder.Environment.IsDevelopment());

builder.Services.AddSingleton(authSettings);
builder.Services.AddSingleton<IAuthService, AdminAuthService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = AdminAuthService.CreateValidationParameters(authSettings);
        options.Events = new JwtBearerEvents
        {
            // 前端用 <a href target="_blank"> 開 PDF 時沒辦法帶 Authorization Header，
            // 所以「只有 PDF 網址」允許用 ?access_token= 帶 Token
            OnMessageReceived = context =>
            {
                var isPdf = context.Request.Path.Value?.EndsWith("/pdf", StringComparison.OrdinalIgnoreCase) == true;
                if (isPdf && context.Request.Query.TryGetValue("access_token", out var token))
                    context.Token = token;

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// 防止暴力猜密碼：同一個 IP 每分鐘最多登入 5 次
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

// 雲端平台前面有一層代理，要讀 X-Forwarded-For 才拿得到使用者真正的 IP
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddControllers()
    .AddJsonOptions(o =>
        // enum 在 JSON 裡顯示成 "Draft" 而不是 0
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// CORS：允許 Blazor 前端（不同的網址／Port）呼叫 API。
// 本機設定在 appsettings.json；雲端用環境變數 Cors__AllowedOrigins__0=https://你的前端網址
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? new[] { "http://localhost:5090" };
builder.Services.AddCors(options =>
    options.AddPolicy("Web", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    // Swagger 右上角會多一個 Authorize 按鈕，貼上登入拿到的 Token 就能測試
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "先呼叫 POST /api/auth/login 取得 token，貼在這裡（不用加 Bearer）"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// ───────── 雲端部署用：啟動時自動建立／更新資料表 ─────────
// 環境變數 Database__MigrateOnStartup=true
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

// ───────── 示範資料：dotnet run -- --seed [--reset] ─────────
// 建立完資料就結束程式，不會啟動 API
if (args.Contains("--seed"))
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<DemoDataSeeder>();

    try
    {
        await seeder.SeedAsync(reset: args.Contains("--reset"));
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine(ex.Message);
        Environment.ExitCode = 1;
    }

    return;
}

// ───────── Demo 站用：資料庫是空的就自動建立示範資料 ─────────
// 環境變數 Database__SeedDemoDataIfEmpty=true（正式給客戶用時不要開）
if (app.Configuration.GetValue<bool>("Database:SeedDemoDataIfEmpty"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (!await db.Customers.AnyAsync())
        await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync(reset: false);
}

app.UseForwardedHeaders();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("Web");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// 所有 API 預設都要登入；登入 API 本身用 [AllowAnonymous] 例外
app.MapControllers().RequireAuthorization();

// 給雲端平台檢查服務是否活著
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

app.Run();
