using System.Net;
using System.Net.Http.Json;
using Bookstore.Application.DTOs.Auth;
using Bookstore.Application.DTOs.Cart;
using Bookstore.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bookstore.IntegrationTests;

public class CartTests
{
    [Fact]
    public async Task Cart_AddIncrementUpdateRemove_AndEmptyRetrieval_WorkAndPersist()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کلیدر",
            price: 450000m,
            stockQuantity: 8);
        using var customer = await RegisterCustomerAsync(admin, "cart-basic@example.com");
        var customerId = await GetUserIdAsync(customer);

        var empty = await GetCartAsync(customer);
        Assert.Empty(empty.Items);
        Assert.Equal(0m, empty.TotalAmount);
        Assert.Equal(0, empty.TotalItems);

        var added = await AddToCartAsync(customer, book.Id, 2);
        var item = Assert.Single(added.Items);
        Assert.Equal(book.Id, item.BookId);
        Assert.Equal("کلیدر", item.Title);
        Assert.Equal("محمود دولت‌آبادی", item.Author);
        Assert.Null(item.CoverUrl);
        Assert.Equal(450000m, item.UnitPrice);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(900000m, item.LineTotal);
        Assert.Equal(8, item.StockQuantity);
        Assert.True(item.IsAvailable);
        Assert.Equal(900000m, added.TotalAmount);
        Assert.Equal(2, added.TotalItems);

        var incremented = await AddToCartAsync(customer, book.Id, 3);
        item = Assert.Single(incremented.Items);
        Assert.Equal(5, item.Quantity);
        Assert.Equal(2250000m, item.LineTotal);
        Assert.Equal(2250000m, incremented.TotalAmount);
        Assert.Equal(5, incremented.TotalItems);

        var updateResponse = await customer.PutJsonAsync(
            $"/api/v1/cart/items/{book.Id}",
            new { quantity = 4 });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<CartDto>();
        Assert.NotNull(updated);
        item = Assert.Single(updated!.Items);
        Assert.Equal(4, item.Quantity);
        Assert.Equal(1800000m, item.LineTotal);
        Assert.Equal(1800000m, updated.TotalAmount);
        Assert.Equal(4, updated.TotalItems);

        using (var scope = admin.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
            var carts = await db.Carts
                .AsNoTracking()
                .Include(cart => cart.Items)
                .Where(cart => cart.UserId == customerId)
                .ToListAsync();
            var storedCart = Assert.Single(carts);
            var storedItem = Assert.Single(storedCart.Items);
            Assert.Equal(book.Id, storedItem.BookId);
            Assert.Equal(4, storedItem.Quantity);
        }

        var deleteResponse = await customer.DeleteAsync($"/api/v1/cart/items/{book.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var afterDelete = await GetCartAsync(customer);
        Assert.Empty(afterDelete.Items);
        Assert.Equal(0m, afterDelete.TotalAmount);
        Assert.Equal(0, afterDelete.TotalItems);

        var deleteAgain = await customer.DeleteAsync($"/api/v1/cart/items/{book.Id}");
        await AuthTestClient.AssertProblemAsync(deleteAgain, HttpStatusCode.NotFound);

        var updateMissing = await customer.PutJsonAsync(
            $"/api/v1/cart/items/{book.Id}",
            new { quantity = 1 });
        await AuthTestClient.AssertProblemAsync(updateMissing, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Cart_InvalidQuantities_MissingInactiveBooks_InactiveCategory_AndStockOverflow_AreRejected()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var otherCategory = await CatalogTestHelper.CreateCategoryAsync(admin, "شعر");
        var activeBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب فعال",
            stockQuantity: 3);
        var inactiveBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب غیرفعال",
            stockQuantity: 5);
        var inactiveCategoryBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            otherCategory.Id,
            title: "کتاب دسته غیرفعال",
            stockQuantity: 5);

        var deactivateBook = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{inactiveBook.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateBook.StatusCode);

        var deactivateCategory = await admin.PatchJsonAsync(
            $"/api/v1/admin/categories/{otherCategory.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateCategory.StatusCode);

        using var customer = await RegisterCustomerAsync(admin, "cart-reject@example.com");

        var zeroQuantity = await customer.PostJsonAsync(
            "/api/v1/cart/items",
            new { bookId = activeBook.Id, quantity = 0 });
        await AuthTestClient.AssertProblemAsync(zeroQuantity, HttpStatusCode.BadRequest);

        var negativeQuantity = await customer.PostJsonAsync(
            "/api/v1/cart/items",
            new { bookId = activeBook.Id, quantity = -2 });
        await AuthTestClient.AssertProblemAsync(negativeQuantity, HttpStatusCode.BadRequest);

        var nonIntQuantity = await customer.PostJsonAsync(
            "/api/v1/cart/items",
            new { bookId = activeBook.Id, quantity = "abc" });
        await AuthTestClient.AssertProblemAsync(nonIntQuantity, HttpStatusCode.BadRequest);

        var missingBookId = await customer.PostJsonAsync(
            "/api/v1/cart/items",
            new { quantity = 1 });
        await AuthTestClient.AssertProblemAsync(missingBookId, HttpStatusCode.BadRequest);

        var negativeBookId = await customer.PostJsonAsync(
            "/api/v1/cart/items",
            new { bookId = -1, quantity = 1 });
        await AuthTestClient.AssertProblemAsync(negativeBookId, HttpStatusCode.BadRequest);

        var updateZero = await customer.PutJsonAsync(
            $"/api/v1/cart/items/{activeBook.Id}",
            new { quantity = 0 });
        await AuthTestClient.AssertProblemAsync(updateZero, HttpStatusCode.BadRequest);

        var updateNegative = await customer.PutJsonAsync(
            $"/api/v1/cart/items/{activeBook.Id}",
            new { quantity = -1 });
        await AuthTestClient.AssertProblemAsync(updateNegative, HttpStatusCode.BadRequest);

        var updateNonInt = await customer.PutJsonAsync(
            $"/api/v1/cart/items/{activeBook.Id}",
            new { quantity = "abc" });
        await AuthTestClient.AssertProblemAsync(updateNonInt, HttpStatusCode.BadRequest);

        var missingBook = await customer.PostJsonAsync(
            "/api/v1/cart/items",
            new { bookId = 999999, quantity = 1 });
        await AuthTestClient.AssertProblemAsync(missingBook, HttpStatusCode.NotFound);

        var inactiveBookResponse = await customer.PostJsonAsync(
            "/api/v1/cart/items",
            new { bookId = inactiveBook.Id, quantity = 1 });
        await AuthTestClient.AssertProblemAsync(inactiveBookResponse, HttpStatusCode.Conflict);

        var inactiveCategoryResponse = await customer.PostJsonAsync(
            "/api/v1/cart/items",
            new { bookId = inactiveCategoryBook.Id, quantity = 1 });
        await AuthTestClient.AssertProblemAsync(inactiveCategoryResponse, HttpStatusCode.Conflict);

        var exceedsStock = await customer.PostJsonAsync(
            "/api/v1/cart/items",
            new { bookId = activeBook.Id, quantity = 4 });
        await AuthTestClient.AssertProblemAsync(exceedsStock, HttpStatusCode.Conflict);
        Assert.Empty((await GetCartAsync(customer)).Items);

        var atStock = await AddToCartAsync(customer, activeBook.Id, 3);
        Assert.Equal(3, Assert.Single(atStock.Items).Quantity);

        var incrementExceedsStock = await customer.PostJsonAsync(
            "/api/v1/cart/items",
            new { bookId = activeBook.Id, quantity = 1 });
        await AuthTestClient.AssertProblemAsync(incrementExceedsStock, HttpStatusCode.Conflict);

        var updateExceedsStock = await customer.PutJsonAsync(
            $"/api/v1/cart/items/{activeBook.Id}",
            new { quantity = 4 });
        await AuthTestClient.AssertProblemAsync(updateExceedsStock, HttpStatusCode.Conflict);

        var unchanged = await GetCartAsync(customer);
        var unchangedItem = Assert.Single(unchanged.Items);
        Assert.Equal(3, unchangedItem.Quantity);
        Assert.Equal(unchangedItem.UnitPrice * 3, unchanged.TotalAmount);

        var deactivateActiveBook = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{activeBook.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateActiveBook.StatusCode);

        var updateInactive = await customer.PutJsonAsync(
            $"/api/v1/cart/items/{activeBook.Id}",
            new { quantity = 2 });
        await AuthTestClient.AssertProblemAsync(updateInactive, HttpStatusCode.Conflict);

        var stillPresent = await GetCartAsync(customer);
        var stillPresentItem = Assert.Single(stillPresent.Items);
        Assert.Equal(3, stillPresentItem.Quantity);
        Assert.False(stillPresentItem.IsAvailable);
    }

    [Fact]
    public async Task Cart_UnavailableItems_RemainVisibleFlagged_WithoutMutatingQuantity()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب آزمون",
            price: 120000m,
            stockQuantity: 5);
        using var customer = await RegisterCustomerAsync(admin, "cart-unavailable@example.com");

        await AddToCartAsync(customer, book.Id, 3);

        var reduceStock = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{book.Id}/inventory",
            new { stockQuantity = 2 });
        Assert.Equal(HttpStatusCode.OK, reduceStock.StatusCode);

        var stockReducedCart = await GetCartAsync(customer);
        var stockReducedItem = Assert.Single(stockReducedCart.Items);
        Assert.Equal(3, stockReducedItem.Quantity);
        Assert.Equal(2, stockReducedItem.StockQuantity);
        Assert.False(stockReducedItem.IsAvailable);
        Assert.Equal(360000m, stockReducedItem.LineTotal);
        Assert.Equal(360000m, stockReducedCart.TotalAmount);

        var deactivateCategory = await admin.PatchJsonAsync(
            $"/api/v1/admin/categories/{category.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateCategory.StatusCode);

        var inactiveCategoryCart = await GetCartAsync(customer);
        var inactiveCategoryItem = Assert.Single(inactiveCategoryCart.Items);
        Assert.Equal(3, inactiveCategoryItem.Quantity);
        Assert.False(inactiveCategoryItem.IsAvailable);

        var reactivateCategory = await admin.PatchJsonAsync(
            $"/api/v1/admin/categories/{category.Id}/activation",
            new { isActive = true });
        Assert.Equal(HttpStatusCode.OK, reactivateCategory.StatusCode);

        var restoreStock = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{book.Id}/inventory",
            new { stockQuantity = 5 });
        Assert.Equal(HttpStatusCode.OK, restoreStock.StatusCode);

        var deactivateBook = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{book.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateBook.StatusCode);

        var inactiveBookCart = await GetCartAsync(customer);
        var inactiveBookItem = Assert.Single(inactiveBookCart.Items);
        Assert.Equal(3, inactiveBookItem.Quantity);
        Assert.Equal(5, inactiveBookItem.StockQuantity);
        Assert.False(inactiveBookItem.IsAvailable);

        var deleteResponse = await customer.DeleteAsync($"/api/v1/cart/items/{book.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Empty((await GetCartAsync(customer)).Items);
    }

    [Fact]
    public async Task Carts_AreIndependentPerUser_AndOneUserCannotAffectAnother()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب اول",
            price: 200000m,
            stockQuantity: 10);
        var secondBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب دوم",
            price: 150000m,
            stockQuantity: 10);
        using var userA = await RegisterCustomerAsync(admin, "cart-a@example.com");
        using var userB = await RegisterCustomerAsync(admin, "cart-b@example.com");
        var userAId = await GetUserIdAsync(userA);
        var userBId = await GetUserIdAsync(userB);
        Assert.NotEqual(userAId, userBId);

        var addedA = await AddToCartAsync(userA, book.Id, 2);
        Assert.Equal(400000m, addedA.TotalAmount);

        var emptyB = await GetCartAsync(userB);
        Assert.Empty(emptyB.Items);
        Assert.Equal(0m, emptyB.TotalAmount);
        Assert.Equal(0, emptyB.TotalItems);

        var addedB = await AddToCartAsync(userB, book.Id, 1);
        Assert.Equal(1, Assert.Single(addedB.Items).Quantity);
        Assert.Equal(200000m, addedB.TotalAmount);

        var cartA = await GetCartAsync(userA);
        Assert.Equal(2, Assert.Single(cartA.Items).Quantity);
        Assert.Equal(400000m, cartA.TotalAmount);

        await AddToCartAsync(userA, secondBook.Id, 1);

        var removeB = await userB.DeleteAsync($"/api/v1/cart/items/{secondBook.Id}");
        await AuthTestClient.AssertProblemAsync(removeB, HttpStatusCode.NotFound);

        var updateB = await userB.PutJsonAsync(
            $"/api/v1/cart/items/{secondBook.Id}",
            new { quantity = 5 });
        await AuthTestClient.AssertProblemAsync(updateB, HttpStatusCode.NotFound);

        var cartAAfter = await GetCartAsync(userA);
        Assert.Equal(2, cartAAfter.Items.Count);
        Assert.Equal(2, Assert.Single(cartAAfter.Items, item => item.BookId == book.Id).Quantity);
        Assert.Equal(1, Assert.Single(cartAAfter.Items, item => item.BookId == secondBook.Id).Quantity);
        Assert.Equal(550000m, cartAAfter.TotalAmount);

        var cartBAfter = await GetCartAsync(userB);
        var itemB = Assert.Single(cartBAfter.Items);
        Assert.Equal(book.Id, itemB.BookId);
        Assert.Equal(1, itemB.Quantity);

        using var scope = admin.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
        var carts = await db.Carts
            .AsNoTracking()
            .Include(cart => cart.Items)
            .Where(cart => cart.UserId == userAId || cart.UserId == userBId)
            .ToListAsync();
        Assert.Equal(2, carts.Count);
        Assert.Equal(2, Assert.Single(carts, cart => cart.UserId == userAId).Items.Count);
        Assert.Single(Assert.Single(carts, cart => cart.UserId == userBId).Items);
        Assert.NotEqual(
            Assert.Single(carts, cart => cart.UserId == userAId).Id,
            Assert.Single(carts, cart => cart.UserId == userBId).Id);
    }

    [Fact]
    public async Task Cart_UsesDatabasePrices_IgnoresClientSuppliedFields_AndReflectsPriceChanges()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        const string description = "توضیحات کتاب آزمون";
        var book = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب قیمت",
            description: description,
            price: 450000m,
            stockQuantity: 8);
        using var customer = await RegisterCustomerAsync(admin, "cart-price@example.com");
        var customerId = await GetUserIdAsync(customer);

        var addResponse = await customer.PostJsonAsync(
            "/api/v1/cart/items",
            new
            {
                bookId = book.Id,
                quantity = 2,
                unitPrice = 1m,
                price = 1m,
                lineTotal = 1m,
                totalAmount = 1m,
                totalItems = 999,
                userId = "attacker",
                cartId = 999
            });
        Assert.Equal(HttpStatusCode.OK, addResponse.StatusCode);
        var added = await addResponse.Content.ReadFromJsonAsync<CartDto>();
        Assert.NotNull(added);
        var item = Assert.Single(added!.Items);
        Assert.Equal(450000m, item.UnitPrice);
        Assert.Equal(900000m, item.LineTotal);
        Assert.Equal(900000m, added.TotalAmount);
        Assert.Equal(2, added.TotalItems);

        using (var scope = admin.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
            var storedCart = await db.Carts.AsNoTracking().SingleAsync();
            Assert.Equal(customerId, storedCart.UserId);
        }

        var updateBook = await admin.PutJsonAsync(
            $"/api/v1/admin/books/{book.Id}",
            new
            {
                title = book.Title,
                author = book.Author,
                description,
                price = 525000m,
                categoryId = category.Id
            });
        Assert.Equal(HttpStatusCode.OK, updateBook.StatusCode);

        var repricedCart = await GetCartAsync(customer);
        var repricedItem = Assert.Single(repricedCart.Items);
        Assert.Equal(525000m, repricedItem.UnitPrice);
        Assert.Equal(2, repricedItem.Quantity);
        Assert.Equal(1050000m, repricedItem.LineTotal);
        Assert.Equal(1050000m, repricedCart.TotalAmount);
        Assert.Equal(2, repricedCart.TotalItems);
    }

    [Fact]
    public async Task Cart_AnonymousAccess_Returns401ProblemDetails()
    {
        using var anonymous = AuthTestClient.Create();

        var getResponse = await anonymous.Client.GetAsync("/api/v1/cart");
        await AuthTestClient.AssertProblemAsync(getResponse, HttpStatusCode.Unauthorized);

        var postResponse = await anonymous.PostJsonAsync(
            "/api/v1/cart/items",
            new { bookId = 1, quantity = 1 });
        await AuthTestClient.AssertProblemAsync(postResponse, HttpStatusCode.Unauthorized);

        var putResponse = await anonymous.PutJsonAsync(
            "/api/v1/cart/items/1",
            new { quantity = 1 });
        await AuthTestClient.AssertProblemAsync(putResponse, HttpStatusCode.Unauthorized);

        var deleteResponse = await anonymous.DeleteAsync("/api/v1/cart/items/1");
        await AuthTestClient.AssertProblemAsync(deleteResponse, HttpStatusCode.Unauthorized);
    }

    private static async Task<AuthTestClient> RegisterCustomerAsync(
        AuthTestClient admin,
        string email,
        string fullName = "مشتری آزمون")
    {
        var customer = admin.CreateSecondaryClient();
        var response = await customer.RegisterAsync(fullName, email, "Customer123");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return customer;
    }

    private static async Task<string> GetUserIdAsync(AuthTestClient client)
    {
        var response = await client.GetMeAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);
        return user!.Id;
    }

    private static async Task<CartDto> GetCartAsync(AuthTestClient client)
    {
        var response = await client.Client.GetAsync("/api/v1/cart");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cart = await response.Content.ReadFromJsonAsync<CartDto>();
        Assert.NotNull(cart);
        return cart!;
    }

    private static async Task<CartDto> AddToCartAsync(AuthTestClient client, int bookId, int quantity)
    {
        var response = await client.PostJsonAsync(
            "/api/v1/cart/items",
            new { bookId, quantity });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cart = await response.Content.ReadFromJsonAsync<CartDto>();
        Assert.NotNull(cart);
        return cart!;
    }
}
