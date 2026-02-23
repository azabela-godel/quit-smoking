using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using QuitSmoking.Infrastructure.Persistence;

namespace QuitSmoking.IntegrationTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>JWT secret used in integration tests — must be at least 32 chars.</summary>
    public const string TestJwtSecret = "integration-test-secret-key-32chars!!";

    private SqliteConnection connection = null!;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration(config =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = TestJwtSecret,
                ["Jwt:Issuer"] = "QuitSmoking",
                ["Jwt:Audience"] = "QuitSmoking",
                ["Jwt:AccessTokenExpirationMinutes"] = "15",
                // Suppress all log messages during tests - show only test results
                ["Logging:LogLevel:Default"] = "None",
                ["Logging:LogLevel:Microsoft"] = "None",
                ["Logging:LogLevel:Microsoft.AspNetCore"] = "None",
                ["Logging:LogLevel:Microsoft.AspNetCore.HttpLogging"] = "None",
                ["Logging:LogLevel:Microsoft.EntityFrameworkCore"] = "None",
                ["Logging:LogLevel:QuitSmoking"] = "None"
            });
        });

        builder.ConfigureServices(services =>
        {
            // Remove the DbContext registration AND the provider-specific configuration
            // actions that AddDbContext registers separately. Without removing these,
            // both Npgsql (registered by AddInfrastructure) and Sqlite (added below)
            // would end up in the same EF Core internal service provider, causing:
            // "Services for database providers 'Npgsql...', 'Sqlite...' have been registered."
            services.RemoveAll(typeof(DbContextOptions<QuitSmokingDbContext>));
            services.RemoveAll(typeof(QuitSmokingDbContext));
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<QuitSmokingDbContext>));

            // Disable HTTP logging during tests by setting LoggingFields to None
            services.PostConfigure<Microsoft.AspNetCore.HttpLogging.HttpLoggingOptions>(options =>
            {
                options.LoggingFields = Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.None;
            });

            services.AddDbContext<QuitSmokingDbContext>(options =>
            {
                options.UseSqlite(connection);
            });

            // Reconfigure JWT Bearer to use the test secret
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = "QuitSmoking",
                    ValidAudience = "QuitSmoking",
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestJwtSecret))
                };
            });

            using var scope = services.BuildServiceProvider().CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<QuitSmokingDbContext>();
            dbContext.Database.EnsureCreated();
        });
    }

    public async Task InitializeAsync()
    {
        connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
    }

    public new async Task DisposeAsync()
    {
        await connection.DisposeAsync();
    }
}

