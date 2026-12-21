using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using ReceivableTracker.Api.Data;
using ReceivableTracker.Api.Middleware;
using ReceivableTracker.Api.Repositories;
using ReceivableTracker.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// 資料庫
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// Repository
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();

// Service
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IInvoiceService, InvoiceService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IReportService, ReportService>();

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
