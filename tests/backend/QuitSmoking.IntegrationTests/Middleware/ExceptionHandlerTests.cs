using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace QuitSmoking.IntegrationTests.Middleware;

/// <summary>Verifies the GlobalExceptionHandler returns RFC 9110 ProblemDetails on unhandled errors.</summary>
public sealed class ExceptionHandlerTests : IClassFixture<ExceptionHandlerWebApplicationFactory>
{
    private readonly ExceptionHandlerWebApplicationFactory factory;

    public ExceptionHandlerTests(ExceptionHandlerWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task UnhandledException_Returns500WithProblemDetailsJson()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/test/throw");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"status\":500", body);
        Assert.Contains("unexpected error", body, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Factory that extends <see cref="CustomWebApplicationFactory"/> with a test-only controller
/// assembly so we can trigger a deliberate unhandled exception.
/// </summary>
public sealed class ExceptionHandlerWebApplicationFactory : CustomWebApplicationFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureServices(services =>
        {
            // Register this test assembly so MVC can discover ThrowController below.
            services.AddControllers()
                .AddApplicationPart(typeof(ExceptionHandlerWebApplicationFactory).Assembly);
        });
    }
}

// ─── Test-only controller ───────────────────────────────────────────────────

[ApiController]
[Route("api/test")]
public sealed class ThrowController : ControllerBase
{
    [HttpGet("throw")]
    public IActionResult Throw() => throw new InvalidOperationException("Deliberate test exception.");
}
