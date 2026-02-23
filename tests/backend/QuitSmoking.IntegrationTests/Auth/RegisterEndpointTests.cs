using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using QuitSmoking.Contracts.Auth;
using QuitSmoking.Contracts.Common;
using QuitSmoking.Infrastructure.Persistence;

namespace QuitSmoking.IntegrationTests.Auth;

public sealed class RegisterEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory factory;

    public RegisterEndpointTests(CustomWebApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task Register_WhenRequestIsValid_ReturnsCreatedAndPersistsUser()
    {
        var client = factory.CreateClient();
        var request = new RegisterUserRequest
        {
            Email = "new.user@example.com",
            Password = "StrongPass1!",
            TimeZone = "UTC"
        };

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<RegisterUserResponse>();
        Assert.NotNull(payload);
        Assert.Equal(request.Email, payload!.Email);

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<QuitSmokingDbContext>();
        var userInDb = await dbContext.Users.FindAsync(payload.UserId);

        Assert.NotNull(userInDb);
        Assert.Equal("new.user@example.com", userInDb!.Email);
        Assert.Equal("UTC", userInDb.TimeZone);
    }

    [Fact]
    public async Task Register_WhenEmailAlreadyExists_ReturnsConflict()
    {
        var client = factory.CreateClient();
        var first = new RegisterUserRequest
        {
            Email = "duplicate@example.com",
            Password = "StrongPass1!"
        };
        var second = new RegisterUserRequest
        {
            Email = "DUPLICATE@example.com",
            Password = "StrongPass1!"
        };

        var firstResponse = await client.PostAsJsonAsync("/api/v1/auth/register", first);
        var secondResponse = await client.PostAsJsonAsync("/api/v1/auth/register", second);

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);

        var error = await secondResponse.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("A user with this email already exists.", error!.Message);
    }

    [Fact]
    public async Task Register_WhenPasswordWeak_ReturnsBadRequest()
    {
        var client = factory.CreateClient();
        var request = new RegisterUserRequest
        {
            Email = "weak@example.com",
            Password = "weak"
        };

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("Password must be at least 8 characters long.", error!.Message);
    }
}
