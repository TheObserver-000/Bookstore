using System.Net;
using System.Net.Http.Json;
using Bookstore.Application.DTOs.Books;
using Bookstore.Application.DTOs.Categories;

namespace Bookstore.IntegrationTests;

internal static class CatalogTestHelper
{
    public const string AdminEmail = "admin@bookstore.test";
    public const string AdminPassword = "AdminPass123!";

    public static async Task<AuthTestClient> CreateLoggedInAdminAsync(
        Dictionary<string, string?>? overrides = null)
    {
        var session = AuthTestClient.Create(
            adminEmail: AdminEmail,
            adminPassword: AdminPassword,
            overrides: overrides);

        var login = await session.LoginAsync(AdminEmail, AdminPassword);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return session;
    }

    public static async Task<AdminCategoryDto> CreateCategoryAsync(AuthTestClient admin, string name)
    {
        var response = await admin.PostJsonAsync("/api/v1/admin/categories", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var category = await response.Content.ReadFromJsonAsync<AdminCategoryDto>();
        Assert.NotNull(category);
        return category!;
    }

    public static async Task<AdminBookDto> CreateBookAsync(
        AuthTestClient admin,
        int categoryId,
        string title = "کلیدر",
        string author = "محمود دولت‌آبادی",
        string description = "توضیحات کتاب آزمون",
        decimal price = 450000m,
        int stockQuantity = 8)
    {
        var response = await admin.PostJsonAsync("/api/v1/admin/books", new
        {
            title,
            author,
            description,
            price,
            categoryId,
            stockQuantity
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var book = await response.Content.ReadFromJsonAsync<AdminBookDto>();
        Assert.NotNull(book);
        return book!;
    }
}
