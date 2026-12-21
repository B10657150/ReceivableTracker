using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Drawing;
using ReceivableTracker.Api.Data;
using ReceivableTracker.Api.Documents;
using ReceivableTracker.Api.Middleware;
using ReceivableTracker.Api.Repositories;
using ReceivableTracker.Api.Services;

// PDF：QuestPDF 社群授權（年營收 100 萬美元以下免費），字型只需註冊一次
// 不 using QuestPDF.Infrastructure，因為它也有一個 DocumentSettings，會和我們自己的撞名
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
FontManager.RegisterFontsFromDirectory(Path.Combine(AppContext.BaseDirectory, "Fonts"));

var builder = WebApplication.CreateBuilder(args);

// 資料庫
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// Repository
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IQuoteRepository, QuoteRepository>();

// Service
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

// 用 TimeProvider 取得「今天」，測試時可以換成固定日期
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddControllers()
    .AddJsonOptions(o =>
        // enum 在 JSON 裡顯示成 "Draft" 而不是 0
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// CORS：允許 Blazor 前端（不同的網址／Port）呼叫 API。允許的來源設定在 appsettings.json
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? new[] { "http://localhost:5090" };
builder.Services.AddCors(options =>
    options.AddPolicy("Web", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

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

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("Web");
app.MapControllers();

app.Run();
