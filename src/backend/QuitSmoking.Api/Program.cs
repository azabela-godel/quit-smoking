using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.IdentityModel.Tokens;
using QuitSmoking.Application.Auth;
using QuitSmoking.Application.CollectionWindows;
using QuitSmoking.Application.QuitPlans;
using QuitSmoking.Application.QuitWindows;
using QuitSmoking.Application.Relapses;
using QuitSmoking.Application.SmokingEvents;
using QuitSmoking.Application.Statistics;
using QuitSmoking.Infrastructure;
using QuitSmoking.Infrastructure.Security;
using QuitSmoking.Api.Middleware;

// Clear default inbound claim type mappings so "sub" stays as "sub"
JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddInfrastructure(builder.Configuration);

// Problem details (RFC 9110) + global exception handler
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// CORS
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// HTTP request logging
builder.Services.AddHttpLogging(logging =>
{
    logging.LoggingFields =
        HttpLoggingFields.RequestMethod |
        HttpLoggingFields.RequestPath |
        HttpLoggingFields.ResponseStatusCode |
        HttpLoggingFields.Duration;
});

// Application services
builder.Services.AddScoped<RegisterUserService>();
builder.Services.AddScoped<LoginService>();
builder.Services.AddScoped<RefreshTokenService>();
builder.Services.AddScoped<LogSmokingEventService>();
builder.Services.AddScoped<GetSmokingEventsService>();
builder.Services.AddScoped<GetDailyStatisticsService>();
builder.Services.AddScoped<UpdateSmokingEventService>();
builder.Services.AddScoped<DeleteSmokingEventService>();
builder.Services.AddScoped<CreateCollectionWindowService>();
builder.Services.AddScoped<GetCurrentCollectionWindowService>();
builder.Services.AddScoped<CreateQuitWindowService>();
builder.Services.AddScoped<GetCurrentQuitWindowService>();
builder.Services.AddScoped<SmokingStatisticsService>();
builder.Services.AddScoped<StatisticsComparisonService>();
builder.Services.AddScoped<GenerateQuitPlanService>();
builder.Services.AddScoped<GetCurrentQuitPlanService>();
builder.Services.AddScoped<AcceptQuitPlanService>();
builder.Services.AddScoped<CompleteQuitPlanTaskService>();
builder.Services.AddScoped<LogRelapseService>();
builder.Services.AddScoped<PlanAdjustmentTriggerService>();
builder.Services.AddScoped<AdjustQuitPlanService>();

// JWT authentication
var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
    ?? new JwtSettings();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings.Secret))
        };
    });

builder.Services.AddAuthorization();

// Validate required configuration early so the error message is clear.
if (builder.Environment.IsProduction() || builder.Environment.IsStaging())
{
    var cs = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(cs))
    {
        throw new InvalidOperationException(
            "ConnectionStrings:DefaultConnection is required. " +
            "Set it via environment variable, user secrets, or appsettings.");
    }
}

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.UseCors();
app.UseHttpLogging();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

public partial class Program;
