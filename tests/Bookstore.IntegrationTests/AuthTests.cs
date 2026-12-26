using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bookstore.Application.DTOs.Auth;
using Bookstore.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bookstore.IntegrationTests;

public class AuthTests
{
    [Fact]
    public async Task Register_CreatesCustomer_SignsIn_AndPersistsUser()
    {
        using var session = AuthTestClient.Create();

        var response = await session.RegisterAsync("علی رضایی", "ali@example.com", "Customer123");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        Assert.False(string.IsNullOrWhiteSpace(user!.Id));
        Assert.Equal("علی رضایی", user.FullName);
        Assert.Equal("ali@example.com", user.Email);
        Assert.Equal(["Customer"], user.Roles);

        var setCookieHeaders = AuthTestClient.GetSetCookieHeaders(response);
        Assert.Contains(setCookieHeaders, header =>
            header.Contains("httponly", StringComparison.OrdinalIgnoreCase) &&
            header.Contains("samesite=lax", StringComparison.OrdinalIgnoreCase));

        var meResponse = await session.GetMeAsync();
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var me = await meResponse.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(me);
        Assert.Equal(user.Id, me!.Id);
        Assert.Equal(user.Email, me.Email);

        using var scope = session.Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var stored = await userManager.FindByEmailAsync("ali@example.com");
        Assert.NotNull(stored);
        Assert.Equal("علی رضایی", stored!.FullName);
        Assert.True(await userManager.IsInRoleAsync(stored, "Customer"));
        Assert.False(await userManager.IsInRoleAsync(stored, "Admin"));
    }

    [Fact]
    public async Task Register_DuplicateEmail_IsRejectedWithConflict()
    {
        using var session = AuthTestClient.Create();

        var first = await session.RegisterAsync("First User", "duplicate@example.com", "Customer123");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var duplicate = await session.RegisterAsync("Second User", "DUPLICATE@example.com", "Customer123");
        var payload = await AuthTestClient.AssertProblemAsync(duplicate, HttpStatusCode.Conflict);
        Assert.Contains("already exists", payload.GetProperty("detail").GetString(), StringComparison.OrdinalIgnoreCase);

        using var scope = session.Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Equal(1, await userManager.Users.CountAsync());
    }

    [Fact]
    public async Task Register_InvalidInput_ReturnsValidationProblemDetails()
    {
        using var session = AuthTestClient.Create();

        var response = await session.RegisterAsync("", "not-an-email", "short");
        var payload = await AuthTestClient.AssertProblemAsync(response, HttpStatusCode.BadRequest);

        var errorKeys = payload.GetProperty("errors")
            .EnumerateObject()
            .Select(property => property.Name.ToLowerInvariant())
            .ToArray();

        Assert.Contains("fullname", errorKeys);
        Assert.Contains("email", errorKeys);
        Assert.Contains("password", errorKeys);

        var policyResponse = await session.RegisterAsync("Policy User", "policy@example.com", "passwordonly");
        var policyPayload = await AuthTestClient.AssertProblemAsync(policyResponse, HttpStatusCode.BadRequest);

        var policyErrorKeys = policyPayload.GetProperty("errors")
            .EnumerateObject()
            .Select(property => property.Name.ToLowerInvariant())
            .ToArray();
        Assert.Contains("password", policyErrorKeys);
    }

    [Fact]
    public async Task Login_Logout_Me_Flow_Works_AndInvalidLoginsAreGeneric()
    {
        using var session = AuthTestClient.Create();

        var anonymousMe = await session.GetMeAsync();
        await AuthTestClient.AssertProblemAsync(anonymousMe, HttpStatusCode.Unauthorized);

        var register = await session.RegisterAsync("مریم احمدی", "maryam@example.com", "Customer123");
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        var logout = await session.LogoutAsync();
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var meAfterLogout = await session.GetMeAsync();
        await AuthTestClient.AssertProblemAsync(meAfterLogout, HttpStatusCode.Unauthorized);

        var wrongPassword = await session.LoginAsync("maryam@example.com", "WrongPass123");
        var wrongPayload = await AuthTestClient.AssertProblemAsync(wrongPassword, HttpStatusCode.Unauthorized);

        var unknownEmail = await session.LoginAsync("nobody@example.com", "WrongPass123");
        var unknownPayload = await AuthTestClient.AssertProblemAsync(unknownEmail, HttpStatusCode.Unauthorized);

        Assert.Equal(
            wrongPayload.GetProperty("title").GetString(),
            unknownPayload.GetProperty("title").GetString());
        Assert.Equal(
            wrongPayload.GetProperty("detail").GetString(),
            unknownPayload.GetProperty("detail").GetString());

        var login = await session.LoginAsync("maryam@example.com", "Customer123", rememberMe: true);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var loginCookies = AuthTestClient.GetSetCookieHeaders(login);
        Assert.Contains(loginCookies, header =>
            header.Contains("Identity.Application", StringComparison.OrdinalIgnoreCase) &&
            header.Contains("expires=", StringComparison.OrdinalIgnoreCase));

        var loggedInUser = await login.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(loggedInUser);
        Assert.Equal("maryam@example.com", loggedInUser!.Email);
        Assert.Equal(["Customer"], loggedInUser.Roles);

        var me = await session.GetMeAsync();
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var meUser = await me.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(meUser);
        Assert.Equal(loggedInUser.Id, meUser!.Id);
    }
}
