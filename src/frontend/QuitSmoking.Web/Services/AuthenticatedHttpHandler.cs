using System.Net.Http.Headers;
using QuitSmoking.Web.Auth;

namespace QuitSmoking.Web.Services;

/// <summary>
/// Delegating handler that attaches the stored JWT access token as a Bearer header
/// to every outgoing request. Register this with the named "AuthenticatedApi" HttpClient.
/// </summary>
public sealed class AuthenticatedHttpHandler : DelegatingHandler
{
    private readonly TokenStorageService tokenStorage;

    public AuthenticatedHttpHandler(TokenStorageService tokenStorage)
    {
        this.tokenStorage = tokenStorage;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var token = await tokenStorage.GetAccessTokenAsync();

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
