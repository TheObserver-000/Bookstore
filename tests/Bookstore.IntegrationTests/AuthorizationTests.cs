using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bookstore.Application.DTOs.Auth;

namespace Bookstore.IntegrationTests;

public class AuthorizationTests
{
    [Fact]
    public async Task Anonymous_CannotAccessAdminEndpoint_Returns401ProblemDetails()
    {
        using var session = AuthTestClient.Create();

        var response = await session.Client.GetAsync("/api/v1/admin/books");
        await AuthTestClient.AssertProblemAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Customer_CannotAccessAdminEndpoint_Returns403ProblemDetails()
    {
        using var session = AuthTestClient.Create();
        var register = await session.RegisterAsync("Regular Customer", "customer@example.com", "Customer123");
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        var booksResponse = await session.Client.GetAsync("/api/v1/admin/books");
        await AuthTestClient.AssertProblemAsync(booksResponse, HttpStatusCode.Forbidden);

        var categoriesResponse = await session.Client.GetAsync("/api/v1/admin/categories");
        await AuthTestClient.AssertProblemAsync(categoriesResponse, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task SeededAdmin_CanLogin_AndManageAdminEndpoints()
    {
        using var session = AuthTestClient.Create(
            adminEmail: "admin@bookstore.test",
            adminPassword: "AdminPass123!");

        var login = await session.LoginAsync("admin@bookstore.test", "AdminPass123!");
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var admin = await login.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(admin);
        Assert.Contains("Admin", admin!.Roles);

        var me = await session.GetMeAsync();
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var meUser = await me.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(meUser);
        Assert.Contains("Admin", meUser!.Roles);

        var createCategory = await session.PostJsonAsync(
            "/api/v1/admin/categories",
            new { name = "رمان" });
        Assert.Equal(HttpStatusCode.Created, createCategory.StatusCode);

        var categories = await session.Client.GetAsync("/api/v1/admin/categories");
        Assert.Equal(HttpStatusCode.OK, categories.StatusCode);
        var categoryList = await categories.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, categoryList.ValueKind);
        Assert.Contains(categoryList.EnumerateArray(), item =>
            item.GetProperty("name").GetString() == "رمان");

        var books = await session.Client.GetAsync("/api/v1/admin/books");
        Assert.Equal(HttpStatusCode.OK, books.StatusCode);
    }
}
