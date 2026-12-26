using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bookstore.Application.DTOs.Admin;
using Bookstore.Application.DTOs.Auth;
using Bookstore.Application.DTOs.Common;
using Bookstore.Application.DTOs.Orders;
using Bookstore.Application.Interfaces;
using Bookstore.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bookstore.IntegrationTests;

public class AdminOrderTests
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    [Fact]
    public async Task AdminOrders_ListSupportsFilteringPaginationAndShowsCustomerInfo()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var firstBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب اول",
            price: 250000m,
            stockQuantity: 10);
        var secondBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب دوم",
            price: 100000m,
            stockQuantity: 10);

        using var firstCustomer = await RegisterCustomerAsync(admin, "admin-orders-a@example.com", "مشتری اول");
        using var secondCustomer = await RegisterCustomerAsync(admin, "admin-orders-b@example.com", "مشتری دوم");
        var firstUser = await GetCurrentUserAsync(firstCustomer);

        var firstOrder = await CreateOrderAsync(firstCustomer, firstBook.Id, 2);
        var secondOrder = await CreateOrderAsync(secondCustomer, secondBook.Id, 1);
        var thirdOrder = await CreateOrderAsync(firstCustomer, secondBook.Id, 3);

        var firstPageResponse = await admin.Client.GetAsync("/api/v1/admin/orders?page=1&pageSize=2");
        Assert.Equal(HttpStatusCode.OK, firstPageResponse.StatusCode);
        var firstPage = await ReadAsync<PagedResult<AdminOrderSummaryDto>>(firstPageResponse);
        Assert.Equal(1, firstPage.Page);
        Assert.Equal(2, firstPage.PageSize);
        Assert.Equal(3, firstPage.TotalCount);
        Assert.Equal(2, firstPage.TotalPages);
        Assert.Equal(2, firstPage.Items.Count);
        Assert.Equal(thirdOrder.Id, firstPage.Items[0].Id);
        Assert.Equal(secondOrder.Id, firstPage.Items[1].Id);

        var newest = firstPage.Items[0];
        Assert.Equal("مشتری اول", newest.CustomerName);
        Assert.Equal("admin-orders-a@example.com", newest.CustomerEmail);
        Assert.Equal(OrderStatus.Pending, newest.Status);
        Assert.Equal(300000m, newest.TotalAmount);
        Assert.Equal(3, newest.ItemCount);
        Assert.Equal(thirdOrder.CreatedAtUtc, newest.CreatedAtUtc);

        var secondEntry = firstPage.Items[1];
        Assert.Equal("مشتری دوم", secondEntry.CustomerName);
        Assert.Equal("admin-orders-b@example.com", secondEntry.CustomerEmail);
        Assert.Equal(OrderStatus.Pending, secondEntry.Status);
        Assert.Equal(100000m, secondEntry.TotalAmount);
        Assert.Equal(1, secondEntry.ItemCount);

        var secondPageResponse = await admin.Client.GetAsync("/api/v1/admin/orders?page=2&pageSize=2");
        Assert.Equal(HttpStatusCode.OK, secondPageResponse.StatusCode);
        var secondPage = await ReadAsync<PagedResult<AdminOrderSummaryDto>>(secondPageResponse);
        Assert.Equal(2, secondPage.Page);
        var oldest = Assert.Single(secondPage.Items);
        Assert.Equal(firstOrder.Id, oldest.Id);
        Assert.Equal("مشتری اول", oldest.CustomerName);
        Assert.Equal(500000m, oldest.TotalAmount);
        Assert.Equal(2, oldest.ItemCount);

        var confirmResponse = await ChangeStatusAsync(admin, thirdOrder.Id, "Confirmed", "تایید شد");
        Assert.Equal(OrderStatus.Confirmed, confirmResponse.Status);

        var confirmedListResponse = await admin.Client.GetAsync("/api/v1/admin/orders?status=Confirmed");
        Assert.Equal(HttpStatusCode.OK, confirmedListResponse.StatusCode);
        var confirmedList = await ReadAsync<PagedResult<AdminOrderSummaryDto>>(confirmedListResponse);
        Assert.Equal(1, confirmedList.TotalCount);
        Assert.Equal(thirdOrder.Id, Assert.Single(confirmedList.Items).Id);

        var pendingListResponse = await admin.Client.GetAsync("/api/v1/admin/orders?status=pending");
        Assert.Equal(HttpStatusCode.OK, pendingListResponse.StatusCode);
        var pendingList = await ReadAsync<PagedResult<AdminOrderSummaryDto>>(pendingListResponse);
        Assert.Equal(2, pendingList.TotalCount);
        Assert.DoesNotContain(pendingList.Items, item => item.Id == thirdOrder.Id);

        var invalidStatus = await admin.Client.GetAsync("/api/v1/admin/orders?status=Unknown");
        var invalidPayload = await AuthTestClient.AssertProblemAsync(invalidStatus, HttpStatusCode.BadRequest);
        Assert.True(invalidPayload.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("status", out _));

        var numericStatus = await admin.Client.GetAsync("/api/v1/admin/orders?status=1");
        await AuthTestClient.AssertProblemAsync(numericStatus, HttpStatusCode.BadRequest);

        var invalidPage = await admin.Client.GetAsync("/api/v1/admin/orders?page=0");
        await AuthTestClient.AssertProblemAsync(invalidPage, HttpStatusCode.BadRequest);

        var invalidPageSize = await admin.Client.GetAsync("/api/v1/admin/orders?pageSize=51");
        await AuthTestClient.AssertProblemAsync(invalidPageSize, HttpStatusCode.BadRequest);

        var detailsResponse = await admin.Client.GetAsync($"/api/v1/admin/orders/{firstOrder.Id}");
        Assert.Equal(HttpStatusCode.OK, detailsResponse.StatusCode);
        var details = await ReadAsync<AdminOrderDetailsDto>(detailsResponse);
        Assert.Equal(firstOrder.Id, details.Id);
        Assert.Equal(OrderStatus.Pending, details.Status);
        Assert.Equal(500000m, details.TotalAmount);
        Assert.Equal(firstOrder.CreatedAtUtc, details.CreatedAtUtc);
        Assert.Equal(firstOrder.UpdatedAtUtc, details.UpdatedAtUtc);
        Assert.Equal(firstUser.Id, details.Customer.Id);
        Assert.Equal("مشتری اول", details.Customer.FullName);
        Assert.Equal("admin-orders-a@example.com", details.Customer.Email);

        var item = Assert.Single(details.Items);
        Assert.Equal(firstBook.Id, item.BookId);
        Assert.Equal("کتاب اول", item.BookTitle);
        Assert.Equal(250000m, item.UnitPrice);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(500000m, item.LineTotal);

        var history = Assert.Single(details.StatusHistory);
        Assert.Null(history.FromStatus);
        Assert.Equal(OrderStatus.Pending, history.ToStatus);
        Assert.Equal("مشتری اول", history.ChangedBy);
        Assert.Null(history.Note);

        var missingDetails = await admin.Client.GetAsync("/api/v1/admin/orders/999999");
        await AuthTestClient.AssertProblemAsync(missingDetails, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AdminOrderStatus_ValidChainSucceeds_AndInvalidTransitionsAreRejected()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var adminUser = await GetCurrentUserAsync(admin);
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب وضعیت",
            price: 120000m,
            stockQuantity: 5);
        using var customer = await RegisterCustomerAsync(admin, "admin-orders-status@example.com", "مشتری وضعیت");
        var order = await CreateOrderAsync(customer, book.Id, 2);

        var confirmed = await ChangeStatusAsync(admin, order.Id, "Confirmed", "  تایید سفارش  ");
        Assert.Equal(OrderStatus.Confirmed, confirmed.Status);
        Assert.Equal(2, confirmed.StatusHistory.Count);
        var confirmEntry = confirmed.StatusHistory[^1];
        Assert.Equal(OrderStatus.Pending, confirmEntry.FromStatus);
        Assert.Equal(OrderStatus.Confirmed, confirmEntry.ToStatus);
        Assert.Equal(adminUser.FullName, confirmEntry.ChangedBy);
        Assert.Equal("تایید سفارش", confirmEntry.Note);
        Assert.NotEqual(default, confirmEntry.ChangedAtUtc);
        Assert.True(confirmed.UpdatedAtUtc >= confirmed.CreatedAtUtc);
        Assert.Equal(3, await GetStockAsync(admin, book.Id));

        var shipped = await ChangeStatusAsync(admin, order.Id, "Shipped");
        Assert.Equal(OrderStatus.Shipped, shipped.Status);
        Assert.Equal(3, shipped.StatusHistory.Count);
        var shipEntry = shipped.StatusHistory[^1];
        Assert.Equal(OrderStatus.Confirmed, shipEntry.FromStatus);
        Assert.Equal(OrderStatus.Shipped, shipEntry.ToStatus);
        Assert.Equal(adminUser.FullName, shipEntry.ChangedBy);
        Assert.Null(shipEntry.Note);

        var delivered = await ChangeStatusAsync(admin, order.Id, "Delivered", "تحویل مشتری");
        Assert.Equal(OrderStatus.Delivered, delivered.Status);
        Assert.Equal(4, delivered.StatusHistory.Count);
        var deliverEntry = delivered.StatusHistory[^1];
        Assert.Equal(OrderStatus.Shipped, deliverEntry.FromStatus);
        Assert.Equal(OrderStatus.Delivered, deliverEntry.ToStatus);
        Assert.Equal("تحویل مشتری", deliverEntry.Note);
        Assert.Equal(3, await GetStockAsync(admin, book.Id));

        foreach (var target in new[] { "Confirmed", "Cancelled", "Delivered", "Shipped", "Pending" })
        {
            var response = await admin.PatchJsonAsync(
                $"/api/v1/admin/orders/{order.Id}/status",
                new { status = target });
            await AuthTestClient.AssertProblemAsync(response, HttpStatusCode.Conflict);
        }

        var secondOrder = await CreateOrderAsync(customer, book.Id, 1);
        foreach (var target in new[] { "Shipped", "Delivered", "Pending" })
        {
            var response = await admin.PatchJsonAsync(
                $"/api/v1/admin/orders/{secondOrder.Id}/status",
                new { status = target });
            await AuthTestClient.AssertProblemAsync(response, HttpStatusCode.Conflict);
        }

        var thirdOrder = await CreateOrderAsync(customer, book.Id, 1);
        await ChangeStatusAsync(admin, thirdOrder.Id, "Confirmed");
        await ChangeStatusAsync(admin, thirdOrder.Id, "Shipped");
        var cancelShipped = await admin.PatchJsonAsync(
            $"/api/v1/admin/orders/{thirdOrder.Id}/status",
            new { status = "Cancelled" });
        await AuthTestClient.AssertProblemAsync(cancelShipped, HttpStatusCode.Conflict);

        var tooLongNote = await admin.PatchJsonAsync(
            $"/api/v1/admin/orders/{secondOrder.Id}/status",
            new { status = "Confirmed", note = new string('ن', 501) });
        await AuthTestClient.AssertProblemAsync(tooLongNote, HttpStatusCode.BadRequest);

        var invalidEnum = await admin.PatchJsonAsync(
            $"/api/v1/admin/orders/{secondOrder.Id}/status",
            new { status = "Bogus" });
        await AuthTestClient.AssertProblemAsync(invalidEnum, HttpStatusCode.BadRequest);

        var missingStatus = await admin.PatchJsonAsync(
            $"/api/v1/admin/orders/{secondOrder.Id}/status",
            new { note = "بدون وضعیت" });
        await AuthTestClient.AssertProblemAsync(missingStatus, HttpStatusCode.BadRequest);

        var missingOrder = await admin.PatchJsonAsync(
            "/api/v1/admin/orders/999999/status",
            new { status = "Confirmed" });
        await AuthTestClient.AssertProblemAsync(missingOrder, HttpStatusCode.NotFound);

        Assert.Equal(1, await GetStockAsync(admin, book.Id));

        using var verifyScope = admin.Factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
        var storedOrder = await db.Orders
            .AsNoTracking()
            .Include(item => item.StatusHistory.OrderBy(entry => entry.Id))
            .SingleAsync(item => item.Id == order.Id);
        Assert.Equal(OrderStatus.Delivered, storedOrder.Status);
        Assert.Equal(4, storedOrder.StatusHistory.Count);
        Assert.All(
            storedOrder.StatusHistory.Where(entry => entry.FromStatus is not null),
            entry => Assert.Equal(adminUser.Id, entry.ChangedByUserId));
        Assert.Equal("تایید سفارش", storedOrder.StatusHistory.ElementAt(1).Note);
        Assert.Null(storedOrder.StatusHistory.ElementAt(2).Note);
        Assert.Equal("تحویل مشتری", storedOrder.StatusHistory.ElementAt(3).Note);

        var storedSecond = await db.Orders
            .AsNoTracking()
            .Include(item => item.StatusHistory)
            .SingleAsync(item => item.Id == secondOrder.Id);
        Assert.Equal(OrderStatus.Pending, storedSecond.Status);
        Assert.Single(storedSecond.StatusHistory);

        var storedThird = await db.Orders
            .AsNoTracking()
            .Include(item => item.StatusHistory.OrderBy(entry => entry.Id))
            .SingleAsync(item => item.Id == thirdOrder.Id);
        Assert.Equal(OrderStatus.Shipped, storedThird.Status);
        Assert.Equal(3, storedThird.StatusHistory.Count);
    }

    [Fact]
    public async Task AdminCancel_RestoresStockOnce_OnlyForPendingOrConfirmed()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var adminUser = await GetCurrentUserAsync(admin);
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var firstBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب لغو اول",
            price: 200000m,
            stockQuantity: 8);
        var secondBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب لغو دوم",
            price: 100000m,
            stockQuantity: 5);
        using var customer = await RegisterCustomerAsync(
            admin,
            "admin-orders-cancel@example.com",
            "مشتری لغو ادمین");

        var pendingOrder = await CreateOrderAsync(customer, firstBook.Id, 1);
        var pendingCancel = await ChangeStatusAsync(admin, pendingOrder.Id, "Cancelled", "لغو توسط مدیر");
        Assert.Equal(OrderStatus.Cancelled, pendingCancel.Status);
        Assert.Equal(2, pendingCancel.StatusHistory.Count);
        Assert.Equal(OrderStatus.Pending, pendingCancel.StatusHistory[^1].FromStatus);
        Assert.Equal(OrderStatus.Cancelled, pendingCancel.StatusHistory[^1].ToStatus);
        Assert.Equal(adminUser.FullName, pendingCancel.StatusHistory[^1].ChangedBy);
        Assert.Equal("لغو توسط مدیر", pendingCancel.StatusHistory[^1].Note);
        Assert.Equal(8, await GetStockAsync(admin, firstBook.Id));

        var confirmedOrder = await CreateOrderAsync(customer, firstBook.Id, 2);
        await ChangeStatusAsync(admin, confirmedOrder.Id, "Confirmed");
        Assert.Equal(6, await GetStockAsync(admin, firstBook.Id));

        var confirmedCancel = await ChangeStatusAsync(admin, confirmedOrder.Id, "Cancelled");
        Assert.Equal(OrderStatus.Cancelled, confirmedCancel.Status);
        Assert.Equal(3, confirmedCancel.StatusHistory.Count);
        Assert.Equal(OrderStatus.Confirmed, confirmedCancel.StatusHistory[^1].FromStatus);
        Assert.Equal(OrderStatus.Cancelled, confirmedCancel.StatusHistory[^1].ToStatus);
        Assert.Null(confirmedCancel.StatusHistory[^1].Note);
        Assert.Equal(8, await GetStockAsync(admin, firstBook.Id));

        var secondCancel = await admin.PatchJsonAsync(
            $"/api/v1/admin/orders/{confirmedOrder.Id}/status",
            new { status = "Cancelled" });
        await AuthTestClient.AssertProblemAsync(secondCancel, HttpStatusCode.Conflict);

        var shippedOrder = await CreateOrderAsync(customer, secondBook.Id, 1);
        await ChangeStatusAsync(admin, shippedOrder.Id, "Confirmed");
        await ChangeStatusAsync(admin, shippedOrder.Id, "Shipped");
        var cancelShipped = await admin.PatchJsonAsync(
            $"/api/v1/admin/orders/{shippedOrder.Id}/status",
            new { status = "Cancelled" });
        await AuthTestClient.AssertProblemAsync(cancelShipped, HttpStatusCode.Conflict);

        var deliveredOrder = await CreateOrderAsync(customer, secondBook.Id, 1);
        await ChangeStatusAsync(admin, deliveredOrder.Id, "Confirmed");
        await ChangeStatusAsync(admin, deliveredOrder.Id, "Shipped");
        await ChangeStatusAsync(admin, deliveredOrder.Id, "Delivered");
        var cancelDelivered = await admin.PatchJsonAsync(
            $"/api/v1/admin/orders/{deliveredOrder.Id}/status",
            new { status = "Cancelled" });
        await AuthTestClient.AssertProblemAsync(cancelDelivered, HttpStatusCode.Conflict);

        Assert.Equal(8, await GetStockAsync(admin, firstBook.Id));
        Assert.Equal(3, await GetStockAsync(admin, secondBook.Id));

        using var verifyScope = admin.Factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
        var storedConfirmed = await db.Orders
            .AsNoTracking()
            .Include(item => item.StatusHistory.OrderBy(entry => entry.Id))
            .SingleAsync(item => item.Id == confirmedOrder.Id);
        Assert.Equal(OrderStatus.Cancelled, storedConfirmed.Status);
        Assert.Equal(3, storedConfirmed.StatusHistory.Count);
        Assert.Equal(
            adminUser.Id,
            storedConfirmed.StatusHistory.OrderBy(entry => entry.Id).Last().ChangedByUserId);

        var storedShipped = await db.Orders
            .AsNoTracking()
            .Include(item => item.StatusHistory)
            .SingleAsync(item => item.Id == shippedOrder.Id);
        Assert.Equal(OrderStatus.Shipped, storedShipped.Status);
        Assert.Equal(3, storedShipped.StatusHistory.Count);

        var storedDelivered = await db.Orders
            .AsNoTracking()
            .Include(item => item.StatusHistory)
            .SingleAsync(item => item.Id == deliveredOrder.Id);
        Assert.Equal(OrderStatus.Delivered, storedDelivered.Status);
        Assert.Equal(4, storedDelivered.StatusHistory.Count);
    }

    [Fact]
    public async Task AdminStatusChange_DoubleTransitionGuard_RejectsSecondRequestWithoutDuplicateHistory()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب همزمان",
            price: 100000m,
            stockQuantity: 5);
        using var customer = await RegisterCustomerAsync(admin, "admin-orders-double@example.com", "مشتری همزمان");
        var order = await CreateOrderAsync(customer, book.Id, 2);
        Assert.Equal(3, await GetStockAsync(admin, book.Id));

        var firstResponse = await admin.PatchJsonAsync(
            $"/api/v1/admin/orders/{order.Id}/status",
            new { status = "Confirmed" });
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var secondResponse = await admin.PatchJsonAsync(
            $"/api/v1/admin/orders/{order.Id}/status",
            new { status = "Confirmed", note = "تکرار" });
        await AuthTestClient.AssertProblemAsync(secondResponse, HttpStatusCode.Conflict);

        var thirdResponse = await admin.PatchJsonAsync(
            $"/api/v1/admin/orders/{order.Id}/status",
            new { status = "Cancelled" });
        Assert.Equal(HttpStatusCode.OK, thirdResponse.StatusCode);
        var cancelled = await ReadAsync<AdminOrderDetailsDto>(thirdResponse);
        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        Assert.Equal(3, cancelled.StatusHistory.Count);
        Assert.Equal(5, await GetStockAsync(admin, book.Id));

        var fourthResponse = await admin.PatchJsonAsync(
            $"/api/v1/admin/orders/{order.Id}/status",
            new { status = "Cancelled" });
        await AuthTestClient.AssertProblemAsync(fourthResponse, HttpStatusCode.Conflict);

        Assert.Equal(5, await GetStockAsync(admin, book.Id));
        using var verifyScope = admin.Factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
        var storedOrder = await db.Orders
            .AsNoTracking()
            .Include(item => item.StatusHistory)
            .SingleAsync(item => item.Id == order.Id);
        Assert.Equal(OrderStatus.Cancelled, storedOrder.Status);
        Assert.Equal(3, storedOrder.StatusHistory.Count);
    }

    [Fact]
    public async Task AdminOrderAndDashboardEndpoints_RequireAdminRole()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();
        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(admin, category.Id, stockQuantity: 5);
        using var customer = await RegisterCustomerAsync(
            admin,
            "admin-orders-auth@example.com",
            "مشتری دسترسی");
        var order = await CreateOrderAsync(customer, book.Id, 1);

        var customerList = await customer.Client.GetAsync("/api/v1/admin/orders");
        await AuthTestClient.AssertProblemAsync(customerList, HttpStatusCode.Forbidden);

        var customerDetails = await customer.Client.GetAsync($"/api/v1/admin/orders/{order.Id}");
        await AuthTestClient.AssertProblemAsync(customerDetails, HttpStatusCode.Forbidden);

        var customerStatus = await customer.PatchJsonAsync(
            $"/api/v1/admin/orders/{order.Id}/status",
            new { status = "Confirmed" });
        await AuthTestClient.AssertProblemAsync(customerStatus, HttpStatusCode.Forbidden);

        var customerDashboard = await customer.Client.GetAsync("/api/v1/admin/dashboard");
        await AuthTestClient.AssertProblemAsync(customerDashboard, HttpStatusCode.Forbidden);

        using var anonymous = AuthTestClient.Create();
        var anonymousList = await anonymous.Client.GetAsync("/api/v1/admin/orders");
        await AuthTestClient.AssertProblemAsync(anonymousList, HttpStatusCode.Unauthorized);

        var anonymousDetails = await anonymous.Client.GetAsync($"/api/v1/admin/orders/{order.Id}");
        await AuthTestClient.AssertProblemAsync(anonymousDetails, HttpStatusCode.Unauthorized);

        var anonymousStatus = await anonymous.PatchJsonAsync(
            $"/api/v1/admin/orders/{order.Id}/status",
            new { status = "Confirmed" });
        await AuthTestClient.AssertProblemAsync(anonymousStatus, HttpStatusCode.Unauthorized);

        var anonymousDashboard = await anonymous.Client.GetAsync("/api/v1/admin/dashboard");
        await AuthTestClient.AssertProblemAsync(anonymousDashboard, HttpStatusCode.Unauthorized);

        using var verifyScope = admin.Factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
        var storedOrder = await db.Orders
            .AsNoTracking()
            .Include(item => item.StatusHistory)
            .SingleAsync(item => item.Id == order.Id);
        Assert.Equal(OrderStatus.Pending, storedOrder.Status);
        Assert.Single(storedOrder.StatusHistory);
        Assert.Equal(4, (await db.Books.AsNoTracking().SingleAsync(item => item.Id == book.Id)).StockQuantity);
    }

    [Fact]
    public async Task Dashboard_CountsMatchDatabaseState()
    {
        using var admin = await CatalogTestHelper.CreateLoggedInAdminAsync();

        var emptyResponse = await admin.Client.GetAsync("/api/v1/admin/dashboard");
        Assert.Equal(HttpStatusCode.OK, emptyResponse.StatusCode);
        var empty = await ReadAsync<DashboardSummaryDto>(emptyResponse);
        Assert.Equal(0, empty.TotalBooks);
        Assert.Equal(0, empty.ActiveBooks);
        Assert.Equal(0, empty.TotalCategories);
        Assert.Equal(0, empty.ActiveCategories);
        Assert.Equal(0, empty.TotalCustomers);
        Assert.Equal(0, empty.TotalOrders);
        Assert.Equal(5, empty.OrdersByStatus.Count);
        Assert.All(Enum.GetValues<OrderStatus>(), status => Assert.Equal(0, empty.OrdersByStatus[status]));

        var activeCategory = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var inactiveCategory = await CatalogTestHelper.CreateCategoryAsync(admin, "شعر");
        var deactivateCategory = await admin.PatchJsonAsync(
            $"/api/v1/admin/categories/{inactiveCategory.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateCategory.StatusCode);

        var activeBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            activeCategory.Id,
            title: "کتاب فعال",
            price: 100000m,
            stockQuantity: 20);
        var deactivatedBook = await CatalogTestHelper.CreateBookAsync(
            admin,
            activeCategory.Id,
            title: "کتاب غیرفعال",
            price: 100000m,
            stockQuantity: 5);
        await CatalogTestHelper.CreateBookAsync(
            admin,
            activeCategory.Id,
            title: "کتاب سوم",
            price: 100000m,
            stockQuantity: 5);
        var deactivateBook = await admin.PatchJsonAsync(
            $"/api/v1/admin/books/{deactivatedBook.Id}/activation",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateBook.StatusCode);

        using var customer = await RegisterCustomerAsync(
            admin,
            "admin-dashboard@example.com",
            "مشتری داشبورد");

        var pendingOrder = await CreateOrderAsync(customer, activeBook.Id, 1);
        var confirmedOrder = await CreateOrderAsync(customer, activeBook.Id, 1);
        await ChangeStatusAsync(admin, confirmedOrder.Id, "Confirmed");
        var shippedOrder = await CreateOrderAsync(customer, activeBook.Id, 1);
        await ChangeStatusAsync(admin, shippedOrder.Id, "Confirmed");
        await ChangeStatusAsync(admin, shippedOrder.Id, "Shipped");
        var deliveredOrder = await CreateOrderAsync(customer, activeBook.Id, 1);
        await ChangeStatusAsync(admin, deliveredOrder.Id, "Confirmed");
        await ChangeStatusAsync(admin, deliveredOrder.Id, "Shipped");
        await ChangeStatusAsync(admin, deliveredOrder.Id, "Delivered");
        var cancelledOrder = await CreateOrderAsync(customer, activeBook.Id, 1);
        await ChangeStatusAsync(admin, cancelledOrder.Id, "Cancelled");
        Assert.Equal(OrderStatus.Pending, pendingOrder.Status);

        var summaryResponse = await admin.Client.GetAsync("/api/v1/admin/dashboard");
        Assert.Equal(HttpStatusCode.OK, summaryResponse.StatusCode);
        var summary = await ReadAsync<DashboardSummaryDto>(summaryResponse);
        Assert.Equal(3, summary.TotalBooks);
        Assert.Equal(2, summary.ActiveBooks);
        Assert.Equal(2, summary.TotalCategories);
        Assert.Equal(1, summary.ActiveCategories);
        Assert.Equal(1, summary.TotalCustomers);
        Assert.Equal(5, summary.TotalOrders);
        Assert.Equal(1, summary.OrdersByStatus[OrderStatus.Pending]);
        Assert.Equal(1, summary.OrdersByStatus[OrderStatus.Confirmed]);
        Assert.Equal(1, summary.OrdersByStatus[OrderStatus.Shipped]);
        Assert.Equal(1, summary.OrdersByStatus[OrderStatus.Delivered]);
        Assert.Equal(1, summary.OrdersByStatus[OrderStatus.Cancelled]);

        using var verifyScope = admin.Factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
        Assert.Equal(3, await db.Books.AsNoTracking().CountAsync());
        Assert.Equal(2, await db.Books.AsNoTracking().CountAsync(book => book.IsActive));
        Assert.Equal(2, await db.Categories.AsNoTracking().CountAsync());
        Assert.Equal(1, await db.Categories.AsNoTracking().CountAsync(category => category.IsActive));
        Assert.Equal(5, await db.Orders.AsNoTracking().CountAsync());
    }

    private static async Task<AuthTestClient> RegisterCustomerAsync(
        AuthTestClient admin,
        string email,
        string fullName)
    {
        var customer = admin.CreateSecondaryClient();
        var response = await customer.RegisterAsync(fullName, email, "Customer123");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return customer;
    }

    private static async Task<UserDto> GetCurrentUserAsync(AuthTestClient client)
    {
        var response = await client.GetMeAsync();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserDto>(JsonOptions);
        Assert.NotNull(user);
        return user!;
    }

    private static async Task<OrderDetailsDto> CreateOrderAsync(
        AuthTestClient customer,
        int bookId,
        int quantity)
    {
        var addToCart = await customer.PostJsonAsync(
            "/api/v1/cart/items",
            new { bookId, quantity });
        Assert.Equal(HttpStatusCode.OK, addToCart.StatusCode);

        var createResponse = await customer.PostJsonAsync("/api/v1/orders");
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        return await ReadAsync<OrderDetailsDto>(createResponse);
    }

    private static async Task<AdminOrderDetailsDto> ChangeStatusAsync(
        AuthTestClient admin,
        int orderId,
        string status,
        string? note = null)
    {
        object body = note is null ? new { status } : new { status, note };
        var response = await admin.PatchJsonAsync($"/api/v1/admin/orders/{orderId}/status", body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadAsync<AdminOrderDetailsDto>(response);
    }

    private static async Task<int> GetStockAsync(AuthTestClient admin, int bookId)
    {
        using var scope = admin.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
        return await db.Books
            .AsNoTracking()
            .Where(book => book.Id == bookId)
            .Select(book => book.StockQuantity)
            .SingleAsync();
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
