using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Bookstore.IntegrationTests;

public class RateLimitingTests
{
    [Fact]
    public async Task AuthEndpoints_Return429ProblemDetails_AfterConfiguredLimit()
    {
        using var session = AuthTestClient.Create(overrides: new Dictionary<string, string?>
        {
            ["RateLimiting:Auth:PermitLimit"] = "2",
            ["RateLimiting:Auth:WindowSeconds"] = "60"
        });

        var csrfToken = await session.GetCsrfTokenAsync();

        var first = await session.LoginAsync("nobody@example.com", "WrongPass123", csrfToken: csrfToken);
        var second = await session.LoginAsync("nobody@example.com", "WrongPass123", csrfToken: csrfToken);
        var third = await session.LoginAsync("nobody@example.com", "WrongPass123", csrfToken: csrfToken);

        Assert.Equal(HttpStatusCode.Unauthorized, first.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, second.StatusCode);
        var payload = await AuthTestClient.AssertProblemAsync(third, HttpStatusCode.TooManyRequests);
        Assert.Equal("Too many requests", payload.GetProperty("title").GetString());
    }
}
