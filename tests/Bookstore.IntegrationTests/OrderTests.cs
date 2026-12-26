using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bookstore.Application.DTOs.Auth;
using Bookstore.Application.DTOs.Cart;
using Bookstore.Application.DTOs.Common;
using Bookstore.Application.DTOs.Orders;
using Bookstore.Application.Interfaces;
using Bookstore.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bookstore.IntegrationTests;

public class OrderTests
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    [Fact]
    public async Task Checkout_CreatesOrderFromCart_DecrementsStock_ClearsCartAndPersistsData()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var firstBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کلیدر",
            price: 450000m,
            stockQuantity: 8);
        var secondBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "شعر فارسی",
            author: "شاعر آزمون",
            price: 200000m,
            stockQuantity: 5);

        using var customer = await RegisterCustomerAsync(admin, "orders-checkout@example.com", "مشتری آزمون");
        var customerId = await GetUserIdAsync(customer);
        await AddToCartAsync(customer, firstBook.Id, 2);
        await AddToCartAsync(customer, secondBook.Id, 1);

        var createResponse = await customer.PostJsonAsync("/api/v1/orders");
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var order = await ReadAsync<OrderDetailsDto>(createResponse);

        Assert.True(order.Id > 0);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(1100000m, order.TotalAmount);
        Assert.NotEqual(default, order.CreatedAtUtc);
        Assert.NotEqual(default, order.UpdatedAtUtc);
        Assert.EndsWith($"/api/v1/orders/{order.Id}", createResponse.Headers.Location?.ToString());
        Assert.Equal(2, order.Items.Count);

        var firstItem = Assert.Single(order.Items, item => item.BookId == firstBook.Id);
        Assert.Equal("کلیدر", firstItem.BookTitle);
        Assert.Equal(450000m, firstItem.UnitPrice);
        Assert.Equal(2, firstItem.Quantity);
        Assert.Equal(900000m, firstItem.LineTotal);
        Assert.Null(firstItem.CoverUrl);

        var secondItem = Assert.Single(order.Items, item => item.BookId == secondBook.Id);
        Assert.Equal("شعر فارسی", secondItem.BookTitle);
        Assert.Equal(200000m, secondItem.UnitPrice);
        Assert.Equal(1, secondItem.Quantity);
        Assert.Equal(200000m, secondItem.LineTotal);
        Assert.Null(secondItem.CoverUrl);

        var initialHistory = Assert.Single(order.StatusHistory);
        Assert.Null(initialHistory.FromStatus);
        Assert.Equal(OrderStatus.Pending, initialHistory.ToStatus);
        Assert.Equal("مشتری آزمون", initialHistory.ChangedBy);
        Assert.Null(initialHistory.Note);
        Assert.NotEqual(default, initialHistory.ChangedAtUtc);

        var cartAfterCheckout = await GetCartAsync(customer);
        Assert.Empty(cartAfterCheckout.Items);
        Assert.Equal(0m, cartAfterCheckout.TotalAmount);
        Assert.Equal(0, cartAfterCheckout.TotalItems);

        var detailsResponse = await customer.Client.GetAsync($"/api/v1/orders/{order.Id}");
        Assert.Equal(HttpStatusCode.OK, detailsResponse.StatusCode);
        var details = await ReadAsync<OrderDetailsDto>(detailsResponse);
        Assert.Equal(order.Id, details.Id);
        Assert.Equal(OrderStatus.Pending, details.Status);
        Assert.Equal(1100000m, details.TotalAmount);
        Assert.Equal(2, details.Items.Count);
        Assert.Single(details.StatusHistory);

        var listResponse = await customer.Client.GetAsync("/api/v1/orders");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await ReadAsync<PagedResult<OrderSummaryDto>>(listResponse);
        var summary = Assert.Single(list.Items);
        Assert.Equal(order.Id, summary.Id);
        Assert.Equal(OrderStatus.Pending, summary.Status);
        Assert.Equal(1100000m, summary.TotalAmount);
        Assert.Equal(3, summary.ItemCount);
        Assert.Equal(order.CreatedAtUtc, summary.CreatedAtUtc);
        Assert.Equal(1, list.TotalCount);
        Assert.Equal(1, list.TotalPages);

        using var scope = admin.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
        var storedOrder = await db.Orders
            .AsNoTracking()
            .Include(item => item.Items)
            .Include(item => item.StatusHistory)
            .SingleAsync(item => item.Id == order.Id);
        Assert.Equal(customerId, storedOrder.UserId);
        Assert.Equal(OrderStatus.Pending, storedOrder.Status);
        Assert.Equal(1100000m, storedOrder.TotalAmount);
        Assert.Equal(2, storedOrder.Items.Count);
        var storedHistory = Assert.Single(storedOrder.StatusHistory);
        Assert.Equal(customerId, storedHistory.ChangedByUserId);
        Assert.Null(storedHistory.FromStatus);
        Assert.Equal(OrderStatus.Pending, storedHistory.ToStatus);

        var stocks = await db.Books
            .AsNoTracking()
            .Where(book => book.Id == firstBook.Id || book.Id == secondBook.Id)
            .ToDictionaryAsync(book => book.Id, book => book.StockQuantity);
        Assert.Equal(6, stocks[firstBook.Id]);
        Assert.Equal(4, stocks[secondBook.Id]);
        Assert.Equal(0, await db.CartItems.AsNoTracking().CountAsync());
    }

    [Fact]
    public async Task Checkout_EmptyCart_Returns400_WithoutCreatingOrder()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(admin, category.Id, stockQuantity: 5);
        using var customer = await RegisterCustomerAsync(admin, "orders-empty@example.com");

        var noCartResponse = await customer.PostJsonAsync("/api/v1/orders");
        await AuthTestClient.AssertProblemAsync(noCartResponse, HttpStatusCode.BadRequest);

        await AddToCartAsync(customer, book.Id, 1);
        var remove = await customer.DeleteAsync($"/api/v1/cart/items/{book.Id}");
        Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);

        var emptyCartResponse = await customer.PostJsonAsync("/api/v1/orders");
        await AuthTestClient.AssertProblemAsync(emptyCartResponse, HttpStatusCode.BadRequest);

        using var scope = admin.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
        Assert.Equal(0, await db.Orders.AsNoTracking().CountAsync());
        Assert.Equal(0, await db.OrderItems.AsNoTracking().CountAsync());
        Assert.Equal(0, await db.OrderStatusHistories.AsNoTracking().CountAsync());
        Assert.Equal(5, (await db.Books.AsNoTracking().SingleAsync(item => item.Id == book.Id)).StockQuantity);
    }

    [Fact]
    public async Task Checkout_UnavailableItemOrInsufficientStock_Returns409_AndRollsBackEverything()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var firstBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب اول",
            price: 100000m,
            stockQuantity: 5);
        var secondBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب دوم",
            price: 200000m,
            stockQuantity: 5);

        using var customer = await RegisterCustomerAsync(admin, "orders-conflict@example.com");
        await AddToCartAsync(customer, firstBook.Id, 2);
        await AddToCartAsync(customer, secondBook.Id, 2);

        var deactivateBook = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{secondBook.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateBook.StatusCode);

        var inactiveResponse = await customer.PostJsonAsync("/api/v1/orders");
        await AuthTestClient.AssertProblemAsync(inactiveResponse, HttpStatusCode.Conflict);
        await AssertNoOrdersAndStockAsync(admin, customer, 5, 5, 2, 2);

        var reactivateBook = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{secondBook.Id}/activation",
            new { isActive = true });
        Assert.Equal(HttpStatusCode.OK, reactivateBook.StatusCode);

        var reduceStock = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{secondBook.Id}/inventory",
            new { stockQuantity = 1 });
        Assert.Equal(HttpStatusCode.OK, reduceStock.StatusCode);

        var insufficientStockResponse = await customer.PostJsonAsync("/api/v1/orders");
        await AuthTestClient.AssertProblemAsync(insufficientStockResponse, HttpStatusCode.Conflict);
        await AssertNoOrdersAndStockAsync(admin, customer, 5, 1, 2, 2);

        var restoreStock = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{secondBook.Id}/inventory",
            new { stockQuantity = 5 });
        Assert.Equal(HttpStatusCode.OK, restoreStock.StatusCode);

        var deactivateCategory = await admin.PatchJsonAsync(
            $"/api/v1/admin/categories/{category.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateCategory.StatusCode);

        var inactiveCategoryResponse = await customer.PostJsonAsync("/api/v1/orders");
        await AuthTestClient.AssertProblemAsync(inactiveCategoryResponse, HttpStatusCode.Conflict);
        await AssertNoOrdersAndStockAsync(admin, customer, 5, 5, 2, 2);
    }

    [Fact]
    public async Task Checkout_LastCopy_RunsOutAndSecondCustomerGets409_WithoutOverselling()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "آخرین نسخه",
            price: 100000m,
            stockQuantity: 1);

        using var firstCustomer = await RegisterCustomerAsync(admin, "orders-last-a@example.com");
        using var secondCustomer = await RegisterCustomerAsync(admin, "orders-last-b@example.com");
        await AddToCartAsync(firstCustomer, book.Id, 1);
        await AddToCartAsync(secondCustomer, book.Id, 1);

        var firstOrder = await CreateOrderAsync(firstCustomer);
        Assert.Equal(OrderStatus.Pending, firstOrder.Status);

        var secondResponse = await secondCustomer.PostJsonAsync("/api/v1/orders");
        await AuthTestClient.AssertProblemAsync(secondResponse, HttpStatusCode.Conflict);

        using var scope = admin.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
        Assert.Equal(0, (await db.Books.AsNoTracking().SingleAsync(item => item.Id == book.Id)).StockQuantity);
        Assert.Equal(1, await db.Orders.AsNoTracking().CountAsync());

        var secondOrders = await GetOrdersAsync(secondCustomer);
        Assert.Empty(secondOrders.Items);
        Assert.Equal(0, secondOrders.TotalCount);

        var secondCart = await GetCartAsync(secondCustomer);
        var remainingItem = Assert.Single(secondCart.Items);
        Assert.Equal(book.Id, remainingItem.BookId);
        Assert.Equal(1, remainingItem.Quantity);
        Assert.False(remainingItem.IsAvailable);
    }

    [Fact]
    public async Task Orders_ListDetailsAndCancel_HideOtherUsersOrders_AndRequireAuthentication()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(admin, category.Id, stockQuantity: 5);

        using var owner = await RegisterCustomerAsync(admin, "orders-owner@example.com");
        await AddToCartAsync(owner, book.Id, 1);
        var order = await CreateOrderAsync(owner);

        using var otherCustomer = await RegisterCustomerAsync(admin, "orders-other@example.com");
        var otherList = await GetOrdersAsync(otherCustomer);
        Assert.Empty(otherList.Items);
        Assert.Equal(0, otherList.TotalCount);
        Assert.Equal(0, otherList.TotalPages);

        var otherDetails = await otherCustomer.Client.GetAsync($"/api/v1/orders/{order.Id}");
        await AuthTestClient.AssertProblemAsync(otherDetails, HttpStatusCode.NotFound);

        var otherCancel = await otherCustomer.PostJsonAsync($"/api/v1/orders/{order.Id}/cancel");
        await AuthTestClient.AssertProblemAsync(otherCancel, HttpStatusCode.NotFound);

        var missingOrder = await owner.Client.GetAsync("/api/v1/orders/999999");
        await AuthTestClient.AssertProblemAsync(missingOrder, HttpStatusCode.NotFound);

        using var anonymous = AuthTestClient.Create();
        var anonymousList = await anonymous.Client.GetAsync("/api/v1/orders");
        await AuthTestClient.AssertProblemAsync(anonymousList, HttpStatusCode.Unauthorized);

        var anonymousDetails = await anonymous.Client.GetAsync($"/api/v1/orders/{order.Id}");
        await AuthTestClient.AssertProblemAsync(anonymousDetails, HttpStatusCode.Unauthorized);

        var anonymousCreate = await anonymous.PostJsonAsync("/api/v1/orders");
        await AuthTestClient.AssertProblemAsync(anonymousCreate, HttpStatusCode.Unauthorized);

        var anonymousCancel = await anonymous.PostJsonAsync($"/api/v1/orders/{order.Id}/cancel");
        await AuthTestClient.AssertProblemAsync(anonymousCancel, HttpStatusCode.Unauthorized);

        using var scope = admin.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
        var storedOrder = await db.Orders.AsNoTracking().SingleAsync(item => item.Id == order.Id);
        Assert.Equal(OrderStatus.Pending, storedOrder.Status);
        Assert.Equal(4, (await db.Books.AsNoTracking().SingleAsync(item => item.Id == book.Id)).StockQuantity);
    }

    [Fact]
    public async Task Orders_List_IsPaginatedNewestFirst_AndValidatesPagination()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب صفحه‌بندی",
            price: 100000m,
            stockQuantity: 10);
        using var customer = await RegisterCustomerAsync(admin, "orders-paging@example.com");

        var createdOrders = new List<OrderDetailsDto>();
        for (var i = 0; i < 3; i++)
        {
            await AddToCartAsync(customer, book.Id, 1);
            createdOrders.Add(await CreateOrderAsync(customer));
        }

        var firstPageResponse = await customer.Client.GetAsync("/api/v1/orders?page=1&pageSize=2");
        Assert.Equal(HttpStatusCode.OK, firstPageResponse.StatusCode);
        var firstPage = await ReadAsync<PagedResult<OrderSummaryDto>>(firstPageResponse);
        Assert.Equal(1, firstPage.Page);
        Assert.Equal(2, firstPage.PageSize);
        Assert.Equal(3, firstPage.TotalCount);
        Assert.Equal(2, firstPage.TotalPages);
        Assert.Equal(2, firstPage.Items.Count);
        Assert.Equal(createdOrders[2].Id, firstPage.Items[0].Id);
        Assert.Equal(createdOrders[1].Id, firstPage.Items[1].Id);
        Assert.All(firstPage.Items, item =>
        {
            Assert.Equal(OrderStatus.Pending, item.Status);
            Assert.Equal(100000m, item.TotalAmount);
            Assert.Equal(1, item.ItemCount);
        });

        var secondPageResponse = await customer.Client.GetAsync("/api/v1/orders?page=2&pageSize=2");
        Assert.Equal(HttpStatusCode.OK, secondPageResponse.StatusCode);
        var secondPage = await ReadAsync<PagedResult<OrderSummaryDto>>(secondPageResponse);
        Assert.Equal(2, secondPage.Page);
        Assert.Equal(createdOrders[0].Id, Assert.Single(secondPage.Items).Id);

        var invalidPage = await customer.Client.GetAsync("/api/v1/orders?page=0");
        await AuthTestClient.AssertProblemAsync(invalidPage, HttpStatusCode.BadRequest);

        var invalidPageSizeZero = await customer.Client.GetAsync("/api/v1/orders?pageSize=0");
        await AuthTestClient.AssertProblemAsync(invalidPageSizeZero, HttpStatusCode.BadRequest);

        var invalidPageSizeLarge = await customer.Client.GetAsync("/api/v1/orders?pageSize=51");
        await AuthTestClient.AssertProblemAsync(invalidPageSizeLarge, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CancelPendingOrder_RestoresStockOnce_RecordsHistory_AndSecondCancelReturns409()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var firstBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب اول",
            price: 450000m,
            stockQuantity: 8);
        var secondBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب دوم",
            price: 200000m,
            stockQuantity: 5);

        using var customer = await RegisterCustomerAsync(admin, "orders-cancel@example.com", "مشتری لغو");
        await AddToCartAsync(customer, firstBook.Id, 2);
        await AddToCartAsync(customer, secondBook.Id, 1);
        var order = await CreateOrderAsync(customer);

        var cancelResponse = await customer.PostJsonAsync($"/api/v1/orders/{order.Id}/cancel");
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);
        var cancelled = await ReadAsync<OrderDetailsDto>(cancelResponse);
        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        Assert.Equal(order.TotalAmount, cancelled.TotalAmount);
        Assert.Equal(2, cancelled.Items.Count);
        Assert.True(cancelled.UpdatedAtUtc >= cancelled.CreatedAtUtc);
        Assert.Equal(2, cancelled.StatusHistory.Count);
        Assert.Null(cancelled.StatusHistory[0].FromStatus);
        Assert.Equal(OrderStatus.Pending, cancelled.StatusHistory[0].ToStatus);
        Assert.Equal(OrderStatus.Pending, cancelled.StatusHistory[1].FromStatus);
        Assert.Equal(OrderStatus.Cancelled, cancelled.StatusHistory[1].ToStatus);
        Assert.Equal("مشتری لغو", cancelled.StatusHistory[1].ChangedBy);
        Assert.Null(cancelled.StatusHistory[1].Note);

        using (var scope = admin.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
            var storedOrder = await db.Orders
                .AsNoTracking()
                .Include(item => item.StatusHistory)
                .SingleAsync(item => item.Id == order.Id);
            Assert.Equal(OrderStatus.Cancelled, storedOrder.Status);
            Assert.Equal(2, storedOrder.StatusHistory.Count);
            Assert.Equal(8, (await db.Books.AsNoTracking().SingleAsync(item => item.Id == firstBook.Id)).StockQuantity);
            Assert.Equal(5, (await db.Books.AsNoTracking().SingleAsync(item => item.Id == secondBook.Id)).StockQuantity);
        }

        var secondCancelResponse = await customer.PostJsonAsync($"/api/v1/orders/{order.Id}/cancel");
        await AuthTestClient.AssertProblemAsync(secondCancelResponse, HttpStatusCode.Conflict);

        using (var scope = admin.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
            var storedOrder = await db.Orders
                .AsNoTracking()
                .Include(item => item.StatusHistory)
                .SingleAsync(item => item.Id == order.Id);
            Assert.Equal(OrderStatus.Cancelled, storedOrder.Status);
            Assert.Equal(2, storedOrder.StatusHistory.Count);
            Assert.Equal(8, (await db.Books.AsNoTracking().SingleAsync(item => item.Id == firstBook.Id)).StockQuantity);
            Assert.Equal(5, (await db.Books.AsNoTracking().SingleAsync(item => item.Id == secondBook.Id)).StockQuantity);
        }

        var detailsAfterCancel = await customer.Client.GetAsync($"/api/v1/orders/{order.Id}");
        Assert.Equal(HttpStatusCode.OK, detailsAfterCancel.StatusCode);
        var details = await ReadAsync<OrderDetailsDto>(detailsAfterCancel);
        Assert.Equal(OrderStatus.Cancelled, details.Status);
        Assert.Equal(2, details.StatusHistory.Count);
    }

    [Fact]
    public async Task Customer_CannotCancel_ConfirmedShippedOrDeliveredOrders()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب لغو نشدنی",
            price: 150000m,
            stockQuantity: 5);
        using var customer = await RegisterCustomerAsync(admin, "orders-status@example.com");
        await AddToCartAsync(customer, book.Id, 2);
        var order = await CreateOrderAsync(customer);

        foreach (var status in new[] { OrderStatus.Confirmed, OrderStatus.Shipped, OrderStatus.Delivered })
        {
            using (var scope = admin.Factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
                var storedOrder = await db.Orders.SingleAsync(item => item.Id == order.Id);
                storedOrder.Status = status;
                storedOrder.UpdatedAtUtc = DateTime.UtcNow;
                await db.SaveChangesAsync();
            }

            var cancelResponse = await customer.PostJsonAsync($"/api/v1/orders/{order.Id}/cancel");
            await AuthTestClient.AssertProblemAsync(cancelResponse, HttpStatusCode.Conflict);

            using var verifyScope = admin.Factory.Services.CreateScope();
            var verifyDb = verifyScope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
            var verifiedOrder = await verifyDb.Orders
                .AsNoTracking()
                .Include(item => item.StatusHistory)
                .SingleAsync(item => item.Id == order.Id);
            Assert.Equal(status, verifiedOrder.Status);
            Assert.Single(verifiedOrder.StatusHistory);
            Assert.Equal(3, (await verifyDb.Books.AsNoTracking().SingleAsync(item => item.Id == book.Id)).StockQuantity);
        }
    }

    [Fact]
    public async Task OrderSnapshots_SurviveBookPriceChangeAndDeactivation_AndDetailsUseCurrentCover()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        const string originalTitle = "کلیدر";
        const string originalDescription = "توضیحات اصلی";
        var book = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: originalTitle,
            description: originalDescription,
            price: 450000m,
            stockQuantity: 8);
        using var customer = await RegisterCustomerAsync(admin, "orders-snapshot@example.com");
        await AddToCartAsync(customer, book.Id, 2);
        var order = await CreateOrderAsync(customer);

        var updateResponse = await admin.PutJsonAsync(
            $"/api/v1/admin/books/{book.Id}",
            new
            {
                title = "عنوان جدید",
                author = "نویسنده جدید",
                description = "توضیحات جدید",
                price = 600000m,
                categoryId = category.Id
            });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var deactivateResponse = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{book.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);

        using (var scope = admin.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
            var storedBook = await db.Books.SingleAsync(item => item.Id == book.Id);
            storedBook.CoverImagePath = "/uploads/covers/current-cover.png";
            await db.SaveChangesAsync();
        }

        var publicBook = await admin.Client.GetAsync($"/api/v1/books/{book.Id}");
        await AuthTestClient.AssertProblemAsync(publicBook, HttpStatusCode.NotFound);

        var detailsResponse = await customer.Client.GetAsync($"/api/v1/orders/{order.Id}");
        Assert.Equal(HttpStatusCode.OK, detailsResponse.StatusCode);
        var details = await ReadAsync<OrderDetailsDto>(detailsResponse);
        Assert.Equal(900000m, details.TotalAmount);
        Assert.Equal(OrderStatus.Pending, details.Status);
        var item = Assert.Single(details.Items);
        Assert.Equal(book.Id, item.BookId);
        Assert.Equal(originalTitle, item.BookTitle);
        Assert.Equal(450000m, item.UnitPrice);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(900000m, item.LineTotal);
        Assert.Equal("/uploads/covers/current-cover.png", item.CoverUrl);

        var list = await GetOrdersAsync(customer);
        var summary = Assert.Single(list.Items);
        Assert.Equal(order.Id, summary.Id);
        Assert.Equal(900000m, summary.TotalAmount);
        Assert.Equal(2, summary.ItemCount);

        var cancelResponse = await customer.PostJsonAsync($"/api/v1/orders/{order.Id}/cancel");
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);
        using var verifyScope = admin.Factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
        Assert.Equal(8, (await verifyDb.Books.AsNoTracking().SingleAsync(item => item.Id == book.Id)).StockQuantity);
    }

    private static async Task AssertNoOrdersAndStockAsync(
        AuthTestClient admin,
        AuthTestClient customer,
        int expectedFirstStock,
        int expectedSecondStock,
        int expectedFirstQuantity,
        int expectedSecondQuantity)
    {
        var orders = await GetOrdersAsync(customer);
        Assert.Empty(orders.Items);
        Assert.Equal(0, orders.TotalCount);

        var cart = await GetCartAsync(customer);
        Assert.Equal(2, cart.Items.Count);
        Assert.Equal(expectedFirstQuantity, cart.Items[0].Quantity);
        Assert.Equal(expectedSecondQuantity, cart.Items[1].Quantity);

        using var scope = admin.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
        Assert.Equal(0, await db.Orders.AsNoTracking().CountAsync());
        Assert.Equal(0, await db.OrderItems.AsNoTracking().CountAsync());
        Assert.Equal(0, await db.OrderStatusHistories.AsNoTracking().CountAsync());
        var stocks = await db.Books
            .AsNoTracking()
            .OrderBy(book => book.Id)
            .Select(book => book.StockQuantity)
            .ToListAsync();
        Assert.Equal(new[] { expectedFirstStock, expectedSecondStock }, stocks);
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
        return await ReadAsync<CartDto>(response);
    }

    private static async Task<CartDto> AddToCartAsync(AuthTestClient client, int bookId, int quantity)
    {
        var response = await client.PostJsonAsync(
            "/api/v1/cart/items",
            new { bookId, quantity });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadAsync<CartDto>(response);
    }

    private static async Task<OrderDetailsDto> CreateOrderAsync(AuthTestClient client)
    {
        var response = await client.PostJsonAsync("/api/v1/orders");
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await ReadAsync<OrderDetailsDto>(response);
    }

    private static async Task<PagedResult<OrderSummaryDto>> GetOrdersAsync(
        AuthTestClient client,
        string query = "")
    {
        var response = await client.Client.GetAsync($"/api/v1/orders{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadAsync<PagedResult<OrderSummaryDto>>(response);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        var payload = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        Assert.NotNull(payload);
        return payload!;
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
