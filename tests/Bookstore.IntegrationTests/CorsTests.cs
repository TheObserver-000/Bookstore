using System.Net;

namespace Bookstore.IntegrationTests;

public class CorsTests
{
    [Fact]
    public async Task AllowedOrigin_ReceivesCorsHeaders_WithCredentials()
    {
        using var session = AuthTestClient.Create();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/health");
        request.Headers.TryAddWithoutValidation("Origin", "http://localhost:5173");

        var response = await session.Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("http://localhost:5173", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Equal("true", response.Headers.GetValues("Access-Control-Allow-Credentials").Single());
    }

    [Fact]
    public async Task Preflight_AllowsCsrfHeader_ForUnsafeMethod()
    {
        using var session = AuthTestClient.Create();

        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/auth/login");
        request.Headers.TryAddWithoutValidation("Origin", "http://localhost:5173");
        request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "POST");
        request.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "content-type, x-csrf-token");

        var response = await session.Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("http://localhost:5173", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Equal("true", response.Headers.GetValues("Access-Control-Allow-Credentials").Single());
        Assert.Contains(
            response.Headers.GetValues("Access-Control-Allow-Headers"),
            header => header.Contains("X-CSRF-TOKEN", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task DisallowedOrigin_DoesNotReceiveCorsHeaders()
    {
        using var session = AuthTestClient.Create();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/health");
        request.Headers.TryAddWithoutValidation("Origin", "http://evil.example");

        var response = await session.Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
