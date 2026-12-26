using System.Net;
using Bookstore.Application.DTOs.Auth;
using Bookstore.Infrastructure.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Bookstore.IntegrationTests;

public class AuthLoggingTests
{
    [Fact]
    public async Task FailedLogin_IsLogged_WithoutExposingPassword()
    {
        var loggerProvider = new CapturingLoggerProvider();
        using var session = AuthTestClient.Create(
            configureWebHost: builder => builder.ConfigureLogging(logging => logging.AddProvider(loggerProvider)));

        const string validPassword = "Customer123";
        const string wrongPassword = "SuperSecretWrongPass123!";

        var register = await session.RegisterAsync("Logging User", "logging@example.com", validPassword);
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        var logout = await session.LogoutAsync();
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var failedLogin = await session.LoginAsync("logging@example.com", wrongPassword);
        await AuthTestClient.AssertProblemAsync(failedLogin, HttpStatusCode.Unauthorized);

        var messages = loggerProvider.Messages;
        Assert.Contains(messages, message =>
            message.Contains("Failed login attempt", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(messages, message => message.Contains(wrongPassword, StringComparison.Ordinal));
        Assert.DoesNotContain(messages, message => message.Contains(validPassword, StringComparison.Ordinal));
    }
}
