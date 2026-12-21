using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ReceivableTracker.Web;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ReceivableTracker.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// 預設的 HttpClient 指向前端自己（範本的 sample-data 會用到）
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// ApiClient 用另一個 HttpClient，指向後端 API。網址設定在 wwwroot/appsettings.json
var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5080/";
builder.Services.AddScoped(sp => new AuthService(
    new HttpClient { BaseAddress = new Uri(apiBaseUrl) },
    sp.GetRequiredService<IJSRuntime>()));
builder.Services.AddScoped(sp => new ApiClient(
    new HttpClient { BaseAddress = new Uri(apiBaseUrl) },
    sp.GetRequiredService<AuthService>(),
    sp.GetRequiredService<NavigationManager>()));

await builder.Build().RunAsync();
