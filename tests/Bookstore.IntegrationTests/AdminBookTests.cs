using System.Net;
using System.Net.Http.Json;
using Bookstore.Application.DTOs.Books;
using Bookstore.Application.DTOs.Categories;
using Bookstore.Application.DTOs.Common;

namespace Bookstore.IntegrationTests;

public class AdminCategoryTests
{
    [Fact]
    public async Task Category_CreateUpdateDuplicateAndActivation_Work()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();

        var createResponse = await admin.PostJsonAsync(
            "/api/v1/admin/categories",
            new { name = "  رمان  " });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<AdminCategoryDto>();
        Assert.NotNull(created);
        Assert.Equal("رمان", created!.Name);
        Assert.True(created.IsActive);
        Assert.NotEqual(default, created.CreatedAtUtc);
        Assert.NotEqual(default, created.UpdatedAtUtc);
        Assert.EndsWith(
            $"/api/v1/admin/categories/{created.Id}",
            createResponse.Headers.Location?.ToString());

        var duplicateResponse = await admin.PostJsonAsync(
            "/api/v1/admin/categories",
            new { name = " رمان " });
        var duplicatePayload = await AuthTestClient.AssertProblemAsync(
            duplicateResponse,
            HttpStatusCode.Conflict);
        Assert.Contains("already exists", duplicatePayload.GetProperty("detail").GetString(), StringComparison.OrdinalIgnoreCase);

        var second = await CatalogTestHelper.CreateCategoryAsync(admin, "شعر");

        var updateResponse = await admin.PutJsonAsync(
            $"/api/v1/admin/categories/{created.Id}",
            new { name = "رمان کلاسیک" });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<AdminCategoryDto>();
        Assert.NotNull(updated);
        Assert.Equal("رمان کلاسیک", updated!.Name);

        var duplicateUpdate = await admin.PutJsonAsync(
            $"/api/v1/admin/categories/{created.Id}",
            new { name = "شعر" });
        await AuthTestClient.AssertProblemAsync(duplicateUpdate, HttpStatusCode.Conflict);

        var blankName = await admin.PostJsonAsync(
            "/api/v1/admin/categories",
            new { name = "   " });
        await AuthTestClient.AssertProblemAsync(blankName, HttpStatusCode.BadRequest);

        var tooLong = await admin.PostJsonAsync(
            "/api/v1/admin/categories",
            new { name = new string('ن', 101) });
        await AuthTestClient.AssertProblemAsync(tooLong, HttpStatusCode.BadRequest);

        var missingUpdate = await admin.PutJsonAsync(
            "/api/v1/admin/categories/999999",
            new { name = "ناموجود" });
        await AuthTestClient.AssertProblemAsync(missingUpdate, HttpStatusCode.NotFound);

        var deactivateResponse = await admin.PatchJsonAsync(
            $"/api/v1/admin/categories/{created.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);
        var deactivated = await deactivateResponse.Content.ReadFromJsonAsync<AdminCategoryDto>();
        Assert.NotNull(deactivated);
        Assert.False(deactivated!.IsActive);

        using var anon = admin.CreateSecondaryClient();
        var publicCategoriesResponse = await anon.Client.GetAsync("/api/v1/categories");
        var publicCategories = await publicCategoriesResponse.Content.ReadFromJsonAsync<List<CategoryDto>>();
        Assert.NotNull(publicCategories);
        Assert.DoesNotContain(publicCategories!, category => category.Id == created.Id);
        Assert.Contains(publicCategories!, category => category.Id == second.Id && category.Name == "شعر");

        var adminCategoriesResponse = await admin.Client.GetAsync("/api/v1/admin/categories");
        var adminCategories = await adminCategoriesResponse.Content.ReadFromJsonAsync<List<AdminCategoryDto>>();
        Assert.NotNull(adminCategories);
        Assert.Contains(adminCategories!, category => category.Id == created.Id && !category.IsActive);

        var reactivateResponse = await admin.PatchJsonAsync(
            $"/api/v1/admin/categories/{created.Id}/activation",
            new { isActive = true });
        Assert.Equal(HttpStatusCode.OK, reactivateResponse.StatusCode);

        var missingActivation = await admin.PatchJsonAsync(
            "/api/v1/admin/categories/999999/activation",
            new { isActive = true });
        await AuthTestClient.AssertProblemAsync(missingActivation, HttpStatusCode.NotFound);
    }
}

public class AdminBookTests
{
    [Fact]
    public async Task BookCreate_ValidatesRequiredFieldsPriceStockAndCategory()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var inactiveCategory = await CatalogTestHelper.CreateCategoryAsync(admin, "تاریخ");
        var deactivate = await admin.PatchJsonAsync(
            $"/api/v1/admin/categories/{inactiveCategory.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);

        var invalidRequests = new object[]
        {
            new { title = "", author = "نویسنده", description = "توضیحات", price = 100000m, categoryId = inactiveCategory.Id + 1000, stockQuantity = 1 },
            new { title = "کتاب", author = "نویسنده", description = "توضیحات", price = 0m, categoryId = inactiveCategory.Id + 1000, stockQuantity = 1 },
            new { title = "کتاب", author = "نویسنده", description = "توضیحات", price = 100.123m, categoryId = inactiveCategory.Id + 1000, stockQuantity = 1 },
            new { title = "کتاب", author = "نویسنده", description = "توضیحات", price = 100000m, categoryId = inactiveCategory.Id + 1000, stockQuantity = -1 }
        };

        foreach (var request in invalidRequests)
        {
            var response = await admin.PostJsonAsync("/api/v1/admin/books", request);
            await AuthTestClient.AssertProblemAsync(response, HttpStatusCode.BadRequest);
        }

        var inactiveCategoryResponse = await admin.PostJsonAsync("/api/v1/admin/books", new
        {
            title = "کتاب",
            author = "نویسنده",
            description = "توضیحات",
            price = 100000m,
            categoryId = inactiveCategory.Id,
            stockQuantity = 1
        });
        var inactiveCategoryPayload = await AuthTestClient.AssertProblemAsync(
            inactiveCategoryResponse,
            HttpStatusCode.BadRequest);
        var errorKeys = inactiveCategoryPayload.GetProperty("errors")
            .EnumerateObject()
            .Select(property => property.Name.ToLowerInvariant())
            .ToArray();
        Assert.Contains("categoryid", errorKeys);

        var missingCategoryResponse = await admin.PostJsonAsync("/api/v1/admin/books", new
        {
            title = "کتاب",
            author = "نویسنده",
            description = "توضیحات",
            price = 100000m,
            categoryId = 999999,
            stockQuantity = 1
        });
        await AuthTestClient.AssertProblemAsync(missingCategoryResponse, HttpStatusCode.BadRequest);

        var listResponse = await admin.Client.GetAsync("/api/v1/admin/books?includeInactive=true");
        var list = await listResponse.Content.ReadFromJsonAsync<PagedResult<AdminBookDto>>();
        Assert.NotNull(list);
        Assert.Equal(0, list!.TotalCount);
    }

    [Fact]
    public async Task Book_CreateUpdateInventoryAndActivation_Work()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var novel = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var poetry = await CatalogTestHelper.CreateCategoryAsync(admin, "شعر");
        var history = await CatalogTestHelper.CreateCategoryAsync(admin, "تاریخ");
        var deactivateHistory = await admin.PatchJsonAsync(
            $"/api/v1/admin/categories/{history.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateHistory.StatusCode);

        var createResponse = await admin.PostJsonAsync("/api/v1/admin/books", new
        {
            title = "  کلیدر  ",
            author = "  محمود دولت‌آبادی  ",
            description = "  رمانی بلند و ماندگار  ",
            price = 450000.50m,
            categoryId = novel.Id,
            stockQuantity = 8
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<AdminBookDto>();
        Assert.NotNull(created);
        Assert.Equal("کلیدر", created!.Title);
        Assert.Equal("محمود دولت‌آبادی", created.Author);
        Assert.Equal("رمانی بلند و ماندگار", created.Description);
        Assert.Equal(450000.50m, created.Price);
        Assert.Equal(novel.Id, created.Category.Id);
        Assert.Equal("رمان", created.Category.Name);
        Assert.True(created.Category.IsActive);
        Assert.Equal(8, created.StockQuantity);
        Assert.Null(created.CoverUrl);
        Assert.True(created.IsActive);
        Assert.NotEqual(default, created.CreatedAtUtc);
        Assert.NotEqual(default, created.UpdatedAtUtc);
        Assert.EndsWith(
            $"/api/v1/admin/books/{created.Id}",
            createResponse.Headers.Location?.ToString());

        var getResponse = await admin.Client.GetAsync($"/api/v1/admin/books/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        using var anon = admin.CreateSecondaryClient();
        var publicDetailsResponse = await anon.Client.GetAsync($"/api/v1/books/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, publicDetailsResponse.StatusCode);

        var updateResponse = await admin.PutJsonAsync($"/api/v1/admin/books/{created.Id}", new
        {
            title = "کلیدر (ویرایش)",
            author = "محمود دولت‌آبادی",
            description = "توضیحات تازه",
            price = 500000m,
            categoryId = novel.Id,
            stockQuantity = 999
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<AdminBookDto>();
        Assert.NotNull(updated);
        Assert.Equal("کلیدر (ویرایش)", updated!.Title);
        Assert.Equal(500000m, updated.Price);
        Assert.Equal(8, updated.StockQuantity);
        Assert.True(updated.IsActive);
        Assert.Null(updated.CoverUrl);

        var switchToInactive = await admin.PutJsonAsync($"/api/v1/admin/books/{created.Id}", new
        {
            title = "کلیدر (ویرایش)",
            author = "محمود دولت‌آبادی",
            description = "توضیحات تازه",
            price = 500000m,
            categoryId = history.Id
        });
        await AuthTestClient.AssertProblemAsync(switchToInactive, HttpStatusCode.BadRequest);

        var deactivateNovel = await admin.PatchJsonAsync(
            $"/api/v1/admin/categories/{novel.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateNovel.StatusCode);

        var updateRetainingInactiveCategory = await admin.PutJsonAsync($"/api/v1/admin/books/{created.Id}", new
        {
            title = "کلیدر در دسته غیرفعال",
            author = "محمود دولت‌آبادی",
            description = "توضیحات تازه",
            price = 500000m,
            categoryId = novel.Id
        });
        Assert.Equal(HttpStatusCode.OK, updateRetainingInactiveCategory.StatusCode);

        var switchToAnotherInactive = await admin.PutJsonAsync($"/api/v1/admin/books/{created.Id}", new
        {
            title = "کلیدر",
            author = "محمود دولت‌آبادی",
            description = "توضیحات تازه",
            price = 500000m,
            categoryId = history.Id
        });
        await AuthTestClient.AssertProblemAsync(switchToAnotherInactive, HttpStatusCode.BadRequest);

        var switchToActive = await admin.PutJsonAsync($"/api/v1/admin/books/{created.Id}", new
        {
            title = "کلیدر",
            author = "محمود دولت‌آبادی",
            description = "توضیحات تازه",
            price = 500000m,
            categoryId = poetry.Id
        });
        Assert.Equal(HttpStatusCode.OK, switchToActive.StatusCode);
        var switched = await switchToActive.Content.ReadFromJsonAsync<AdminBookDto>();
        Assert.Equal(poetry.Id, switched!.Category.Id);

        var invalidStock = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{created.Id}/inventory",
            new { stockQuantity = -1 });
        await AuthTestClient.AssertProblemAsync(invalidStock, HttpStatusCode.BadRequest);

        var zeroStock = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{created.Id}/inventory",
            new { stockQuantity = 0 });
        Assert.Equal(HttpStatusCode.OK, zeroStock.StatusCode);
        var zeroStockBook = await zeroStock.Content.ReadFromJsonAsync<AdminBookDto>();
        Assert.Equal(0, zeroStockBook!.StockQuantity);

        var publicZeroStock = await anon.Client.GetAsync($"/api/v1/books/{created.Id}");
        var publicZeroStockBook = await publicZeroStock.Content.ReadFromJsonAsync<BookDetailsDto>();
        Assert.False(publicZeroStockBook!.IsAvailable);

        var restock = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{created.Id}/inventory",
            new { stockQuantity = 25 });
        Assert.Equal(HttpStatusCode.OK, restock.StatusCode);
        var restocked = await restock.Content.ReadFromJsonAsync<AdminBookDto>();
        Assert.Equal(25, restocked!.StockQuantity);

        var publicRestocked = await anon.Client.GetAsync($"/api/v1/books/{created.Id}");
        var publicRestockedBook = await publicRestocked.Content.ReadFromJsonAsync<BookDetailsDto>();
        Assert.True(publicRestockedBook!.IsAvailable);

        var deactivateBook = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{created.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateBook.StatusCode);
        var deactivated = await deactivateBook.Content.ReadFromJsonAsync<AdminBookDto>();
        Assert.False(deactivated!.IsActive);

        var publicListResponse = await anon.Client.GetAsync("/api/v1/books");
        var publicList = await publicListResponse.Content.ReadFromJsonAsync<PagedResult<BookSummaryDto>>();
        Assert.Equal(0, publicList!.TotalCount);

        var reactivateBook = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{created.Id}/activation",
            new { isActive = true });
        Assert.Equal(HttpStatusCode.OK, reactivateBook.StatusCode);
        var reactivated = await reactivateBook.Content.ReadFromJsonAsync<AdminBookDto>();
        Assert.True(reactivated!.IsActive);

        var publicListAgainResponse = await anon.Client.GetAsync("/api/v1/books");
        var publicListAgain = await publicListAgainResponse.Content.ReadFromJsonAsync<PagedResult<BookSummaryDto>>();
        Assert.Equal(1, publicListAgain!.TotalCount);

        var missingUpdate = await admin.PutJsonAsync("/api/v1/admin/books/999999", new
        {
            title = "ناموجود",
            author = "نویسنده",
            description = "توضیحات",
            price = 100000m,
            categoryId = poetry.Id
        });
        await AuthTestClient.AssertProblemAsync(missingUpdate, HttpStatusCode.NotFound);

        var missingInventory = await admin.PatchJsonAsync(
            "/api/v1/admin/books/999999/inventory",
            new { stockQuantity = 1 });
        await AuthTestClient.AssertProblemAsync(missingInventory, HttpStatusCode.NotFound);

        var missingActivation = await admin.PatchJsonAsync(
            "/api/v1/admin/books/999999/activation",
            new { isActive = true });
        await AuthTestClient.AssertProblemAsync(missingActivation, HttpStatusCode.NotFound);
    }
}
