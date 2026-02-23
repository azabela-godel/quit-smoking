using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuitSmoking.Infrastructure.Persistence;

namespace QuitSmoking.IntegrationTests;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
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
                ["Jwt:AccessTokenExpirationMinutes"] = "15"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(DbContextOptions<QuitSmokingDbContext>));
            services.RemoveAll(typeof(QuitSmokingDbContext));

            services.AddDbContext<QuitSmokingDbContext>(options =>
            {
                options.UseSqlite(connection);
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

