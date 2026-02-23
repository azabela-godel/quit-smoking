using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using QuitSmoking.Web;
using QuitSmoking.Web.Auth;
using QuitSmoking.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// API base URL — read from appsettings.json in wwwroot
var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? builder.HostEnvironment.BaseAddress;

// ── Token persistence ─────────────────────────────────────────────────────
builder.Services.AddBlazoredLocalStorage();
builder.Services.AddScoped<TokenStorageService>();

// ── Authentication state ──────────────────────────────────────────────────
builder.Services.AddScoped<CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(
    sp => sp.GetRequiredService<CustomAuthStateProvider>());
builder.Services.AddAuthorizationCore();

// ── HTTP clients ──────────────────────────────────────────────────────────
// Anonymous client — for login / register (no bearer token needed)
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(apiBaseUrl) });

// Authenticated client — for protected API calls (attaches JWT automatically)
builder.Services.AddScoped<AuthenticatedHttpHandler>();
builder.Services.AddHttpClient("AuthenticatedApi",
    client => client.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<AuthenticatedHttpHandler>();

// ── Application services ──────────────────────────────────────────────────
builder.Services.AddScoped<IAuthService, AuthService>();

await builder.Build().RunAsync();
