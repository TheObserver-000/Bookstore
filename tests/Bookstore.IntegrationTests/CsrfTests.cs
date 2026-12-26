using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Bookstore.IntegrationTests;

public class CsrfTests
{
    [Fact]
    public async Task CsrfEndpoint_ReturnsToken_AndSetsExpectedCookieAttributes()
    {
        using var session = AuthTestClient.Create();

        var response = await session.Client.GetAsync("/api/v1/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(payload.GetProperty("token").GetString()));

        var setCookieHeaders = AuthTestClient.GetSetCookieHeaders(response);
        var cookie = Assert.Single(setCookieHeaders, header =>
            header.StartsWith("Bookstore.Antiforgery=", StringComparison.Ordinal));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UnsafeRequest_WithoutCsrfHeader_Returns400ProblemDetails()
    {
        using var session = AuthTestClient.Create();

        var response = await session.LoginAsync("someone@example.com", "Customer123", useCsrf: false);
        var payload = await AuthTestClient.AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.Contains("CSRF", payload.GetProperty("title").GetString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UnsafeRequest_WithInvalidCsrfToken_Returns400ProblemDetails()
    {
        using var session = AuthTestClient.Create();

        var response = await session.LoginAsync(
            "someone@example.com",
            "Customer123",
            csrfToken: "invalid-csrf-token");
        var payload = await AuthTestClient.AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.Contains("CSRF", payload.GetProperty("title").GetString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UnsafeRequest_WithValidCsrfToken_Succeeds()
    {
        using var session = AuthTestClient.Create();

        var response = await session.RegisterAsync("CSRF User", "csrf@example.com", "Customer123");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task OldCsrfToken_IsRejectedAfterAuthenticationChanges_UntilRefreshed()
    {
        using var session = AuthTestClient.Create();

        var anonymousToken = await session.GetCsrfTokenAsync();
        var register = await session.RegisterAsync(
            "Token User",
            "token@example.com",
            "Customer123",
            csrfToken: anonymousToken);
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        var logoutWithOldToken = await session.LogoutAsync(csrfToken: anonymousToken);
        await AuthTestClient.AssertProblemAsync(logoutWithOldToken, HttpStatusCode.BadRequest);

        var logoutWithFreshToken = await session.LogoutAsync();
        Assert.Equal(HttpStatusCode.NoContent, logoutWithFreshToken.StatusCode);
    }
}
