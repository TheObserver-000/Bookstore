using System.Net;
using System.Net.Http.Json;
using Bookstore.Application.DTOs.Books;
using Bookstore.Application.DTOs.Categories;
using Bookstore.Application.DTOs.Common;

namespace Bookstore.IntegrationTests;

public class CatalogTests
{
    [Fact]
    public async Task PublicCatalog_OnlyReturnsActiveBooksInActiveCategories_WithSearchFilterAndPagination()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var novel = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var poetry = await CatalogTestHelper.CreateCategoryAsync(admin, "شعر");
        var history = await CatalogTestHelper.CreateCategoryAsync(admin, "تاریخ");

        var kelidar = await CatalogTestHelper.CreateBookAsync(admin, novel.Id, "کلیدر", stockQuantity: 8);
        var hafez = await CatalogTestHelper.CreateBookAsync(admin, poetry.Id, "دیوان حافظ", stockQuantity: 0);
        var shahnameh = await CatalogTestHelper.CreateBookAsync(admin, poetry.Id, "شاهنامه", stockQuantity: 5);
        var tarikh = await CatalogTestHelper.CreateBookAsync(admin, history.Id, "تاریخ بیهقی", stockQuantity: 6);
        var inactiveBook = await CatalogTestHelper.CreateBookAsync(admin, novel.Id, "ماهی سیاه کوچولو", stockQuantity: 3);

        var deactivateBook = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{inactiveBook.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateBook.StatusCode);

        var deactivateCategory = await admin.PatchJsonAsync(
            $"/api/v1/admin/categories/{history.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateCategory.StatusCode);

        using var anon = admin.CreateSecondaryClient();

        var listResponse = await anon.Client.GetAsync("/api/v1/books");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<PagedResult<BookSummaryDto>>();
        Assert.NotNull(list);
        Assert.Equal(1, list!.Page);
        Assert.Equal(12, list.PageSize);
        Assert.Equal(3, list.TotalCount);
        Assert.Equal(1, list.TotalPages);
        Assert.Equal(3, list.Items.Count);
        Assert.DoesNotContain(list.Items, book => book.Id == inactiveBook.Id);
        Assert.DoesNotContain(list.Items, book => book.Id == tarikh.Id);
        Assert.True(Assert.Single(list.Items, book => book.Id == kelidar.Id).IsAvailable);
        Assert.False(Assert.Single(list.Items, book => book.Id == hafez.Id).IsAvailable);
        Assert.Equal(poetry.Id, Assert.Single(list.Items, book => book.Id == shahnameh.Id).Category.Id);

        var searchResponse = await anon.Client.GetAsync(
            $"/api/v1/books?search={Uri.EscapeDataString("  کلی ")}");
        Assert.Equal(HttpStatusCode.OK, searchResponse.StatusCode);
        var searchResult = await searchResponse.Content.ReadFromJsonAsync<PagedResult<BookSummaryDto>>();
        Assert.NotNull(searchResult);
        Assert.Equal(1, searchResult!.TotalCount);
        Assert.Equal(kelidar.Id, Assert.Single(searchResult.Items).Id);

        var categoryResponse = await anon.Client.GetAsync($"/api/v1/books?categoryId={poetry.Id}");
        Assert.Equal(HttpStatusCode.OK, categoryResponse.StatusCode);
        var categoryResult = await categoryResponse.Content.ReadFromJsonAsync<PagedResult<BookSummaryDto>>();
        Assert.NotNull(categoryResult);
        Assert.Equal(2, categoryResult!.TotalCount);
        Assert.Equal([hafez.Id, shahnameh.Id], categoryResult.Items.Select(book => book.Id).OrderBy(id => id).ToArray());
        Assert.All(categoryResult.Items, book => Assert.Equal(poetry.Id, book.Category.Id));

        var inactiveCategoryResponse = await anon.Client.GetAsync($"/api/v1/books?categoryId={history.Id}");
        Assert.Equal(HttpStatusCode.OK, inactiveCategoryResponse.StatusCode);
        var inactiveCategoryResult = await inactiveCategoryResponse.Content.ReadFromJsonAsync<PagedResult<BookSummaryDto>>();
        Assert.NotNull(inactiveCategoryResult);
        Assert.Equal(0, inactiveCategoryResult!.TotalCount);
        Assert.Empty(inactiveCategoryResult.Items);
        Assert.Equal(0, inactiveCategoryResult.TotalPages);

        var page1Response = await anon.Client.GetAsync("/api/v1/books?page=1&pageSize=2");
        Assert.Equal(HttpStatusCode.OK, page1Response.StatusCode);
        var page1 = await page1Response.Content.ReadFromJsonAsync<PagedResult<BookSummaryDto>>();
        Assert.NotNull(page1);
        Assert.Equal(1, page1!.Page);
        Assert.Equal(2, page1.PageSize);
        Assert.Equal(3, page1.TotalCount);
        Assert.Equal(2, page1.TotalPages);
        Assert.Equal(2, page1.Items.Count);

        var page2Response = await anon.Client.GetAsync("/api/v1/books?page=2&pageSize=2");
        Assert.Equal(HttpStatusCode.OK, page2Response.StatusCode);
        var page2 = await page2Response.Content.ReadFromJsonAsync<PagedResult<BookSummaryDto>>();
        Assert.NotNull(page2);
        Assert.Equal(2, page2!.Page);
        Assert.Single(page2.Items);

        var pagedIds = page1.Items.Concat(page2.Items).Select(book => book.Id).ToArray();
        Assert.Equal(3, pagedIds.Distinct().Count());
        Assert.Contains(kelidar.Id, pagedIds);
        Assert.Contains(hafez.Id, pagedIds);
        Assert.Contains(shahnameh.Id, pagedIds);

        var emptyResponse = await anon.Client.GetAsync(
            $"/api/v1/books?search={Uri.EscapeDataString("ناموجود")}");
        Assert.Equal(HttpStatusCode.OK, emptyResponse.StatusCode);
        var emptyResult = await emptyResponse.Content.ReadFromJsonAsync<PagedResult<BookSummaryDto>>();
        Assert.NotNull(emptyResult);
        Assert.Equal(0, emptyResult!.TotalCount);
        Assert.Empty(emptyResult.Items);
        Assert.Equal(0, emptyResult.TotalPages);

        var categoriesResponse = await anon.Client.GetAsync("/api/v1/categories");
        Assert.Equal(HttpStatusCode.OK, categoriesResponse.StatusCode);
        var categories = await categoriesResponse.Content.ReadFromJsonAsync<List<CategoryDto>>();
        Assert.NotNull(categories);
        Assert.Equal(2, categories!.Count);
        Assert.Contains(categories, category => category.Id == novel.Id && category.Name == "رمان");
        Assert.Contains(categories, category => category.Id == poetry.Id && category.Name == "شعر");
        Assert.DoesNotContain(categories, category => category.Id == history.Id);
    }

    [Theory]
    [InlineData("/api/v1/books?page=0", "page")]
    [InlineData("/api/v1/books?page=-1", "page")]
    [InlineData("/api/v1/books?pageSize=0", "pagesize")]
    [InlineData("/api/v1/books?pageSize=51", "pagesize")]
    [InlineData("/api/v1/books?categoryId=0", "categoryid")]
    public async Task PublicCatalog_InvalidQueryValues_ReturnValidationProblemDetails(string url, string expectedKey)
    {
        using var anon = AuthTestClient.Create();

        var response = await anon.Client.GetAsync(url);
        var payload = await AuthTestClient.AssertProblemAsync(response, HttpStatusCode.BadRequest);

        var errorKeys = payload.GetProperty("errors")
            .EnumerateObject()
            .Select(property => property.Name.ToLowerInvariant())
            .ToArray();
        Assert.Contains(expectedKey, errorKeys);
    }

    [Fact]
    public async Task PublicCatalog_SearchLongerThanLimit_ReturnsValidationProblemDetails()
    {
        using var anon = AuthTestClient.Create();
        var search = new string('x', 101);

        var response = await anon.Client.GetAsync($"/api/v1/books?search={Uri.EscapeDataString(search)}");
        var payload = await AuthTestClient.AssertProblemAsync(response, HttpStatusCode.BadRequest);

        Assert.True(payload.GetProperty("errors").TryGetProperty("search", out _));
    }

    [Fact]
    public async Task PublicBookDetails_ReturnsActiveBookAndHidesInactiveOrInactiveCategory()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کلیدر",
            author: "محمود دولت‌آبادی",
            description: "رمانی بلند و ماندگار",
            price: 450000.50m,
            stockQuantity: 8);

        using var anon = admin.CreateSecondaryClient();

        var detailsResponse = await anon.Client.GetAsync($"/api/v1/books/{book.Id}");
        Assert.Equal(HttpStatusCode.OK, detailsResponse.StatusCode);
        var details = await detailsResponse.Content.ReadFromJsonAsync<BookDetailsDto>();
        Assert.NotNull(details);
        Assert.Equal(book.Id, details!.Id);
        Assert.Equal("کلیدر", details.Title);
        Assert.Equal("محمود دولت‌آبادی", details.Author);
        Assert.Equal("رمانی بلند و ماندگار", details.Description);
        Assert.Equal(450000.50m, details.Price);
        Assert.Null(details.CoverUrl);
        Assert.Equal(category.Id, details.Category.Id);
        Assert.Equal("رمان", details.Category.Name);
        Assert.Equal(8, details.StockQuantity);
        Assert.True(details.IsAvailable);

        var missing = await anon.Client.GetAsync("/api/v1/books/999999");
        await AuthTestClient.AssertProblemAsync(missing, HttpStatusCode.NotFound);

        var deactivateBook = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{book.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateBook.StatusCode);

        var hiddenBook = await anon.Client.GetAsync($"/api/v1/books/{book.Id}");
        await AuthTestClient.AssertProblemAsync(hiddenBook, HttpStatusCode.NotFound);

        var reactivateBook = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{book.Id}/activation",
            new { isActive = true });
        Assert.Equal(HttpStatusCode.OK, reactivateBook.StatusCode);

        var deactivateCategory = await admin.PatchJsonAsync(
            $"/api/v1/admin/categories/{category.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateCategory.StatusCode);

        var hiddenCategoryBook = await anon.Client.GetAsync($"/api/v1/books/{book.Id}");
        await AuthTestClient.AssertProblemAsync(hiddenCategoryBook, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AdminCatalogSeesInactiveBookAndCategory_WhilePublicEndpointsHideThem()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(admin, category.Id);

        var deactivateBook = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{book.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateBook.StatusCode);

        using var anon = admin.CreateSecondaryClient();
        var publicAfterBookDeactivation = await anon.Client.GetAsync("/api/v1/books");
        var publicList = await publicAfterBookDeactivation.Content.ReadFromJsonAsync<PagedResult<BookSummaryDto>>();
        Assert.NotNull(publicList);
        Assert.Equal(0, publicList!.TotalCount);

        var adminDefaultListResponse = await admin.Client.GetAsync("/api/v1/admin/books");
        var adminDefaultList = await adminDefaultListResponse.Content
            .ReadFromJsonAsync<PagedResult<AdminBookDto>>();
        Assert.NotNull(adminDefaultList);
        Assert.Equal(0, adminDefaultList!.TotalCount);

        var adminAllListResponse = await admin.Client.GetAsync("/api/v1/admin/books?includeInactive=true");
        var adminAllList = await adminAllListResponse.Content
            .ReadFromJsonAsync<PagedResult<AdminBookDto>>();
        Assert.NotNull(adminAllList);
        Assert.Equal(1, adminAllList!.TotalCount);
        Assert.False(Assert.Single(adminAllList.Items).IsActive);

        var adminBookResponse = await admin.Client.GetAsync($"/api/v1/admin/books/{book.Id}");
        Assert.Equal(HttpStatusCode.OK, adminBookResponse.StatusCode);
        var adminBook = await adminBookResponse.Content.ReadFromJsonAsync<AdminBookDto>();
        Assert.NotNull(adminBook);
        Assert.False(adminBook!.IsActive);

        var reactivateBook = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{book.Id}/activation",
            new { isActive = true });
        Assert.Equal(HttpStatusCode.OK, reactivateBook.StatusCode);

        var deactivateCategory = await admin.PatchJsonAsync(
            $"/api/v1/admin/categories/{category.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateCategory.StatusCode);

        var publicBooksResponse = await anon.Client.GetAsync("/api/v1/books");
        var publicBooks = await publicBooksResponse.Content.ReadFromJsonAsync<PagedResult<BookSummaryDto>>();
        Assert.Equal(0, publicBooks!.TotalCount);

        var publicBookDetails = await anon.Client.GetAsync($"/api/v1/books/{book.Id}");
        await AuthTestClient.AssertProblemAsync(publicBookDetails, HttpStatusCode.NotFound);

        var publicCategoriesResponse = await anon.Client.GetAsync("/api/v1/categories");
        var publicCategories = await publicCategoriesResponse.Content.ReadFromJsonAsync<List<CategoryDto>>();
        Assert.Empty(publicCategories!);

        var adminCategoriesResponse = await admin.Client.GetAsync("/api/v1/admin/categories");
        var adminCategories = await adminCategoriesResponse.Content
            .ReadFromJsonAsync<List<AdminCategoryDto>>();
        Assert.Contains(adminCategories!, item => item.Id == category.Id && !item.IsActive);

        var adminCardsResponse = await admin.Client.GetAsync("/api/v1/admin/books?includeInactive=true");
        var adminBooks = await adminCardsResponse.Content.ReadFromJsonAsync<PagedResult<AdminBookDto>>();
        Assert.Contains(adminBooks!.Items, item => item.Id == book.Id && !item.Category.IsActive);
    }
}
