using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bookstore.Application.DTOs.Auth;
using Bookstore.Application.DTOs.Orders;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace Bookstore.IntegrationTests;

public class AdminOrderLoggingTests
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    [Fact]
    public async Task AdminOrderStatusChange_IsLogged_WithoutSensitiveData()
    {
        var loggerProvider = new CapturingLoggerProvider();
        using var admin = AuthTestClient.Create(
            adminEmail: CatalogTestHelper.AdminEmail,
            adminPassword: CatalogTestHelper.AdminPassword,
            configureWebHost: builder => builder.ConfigureLogging(
                logging => logging.AddProvider(loggerProvider)));

        var adminLogin = await admin.LoginAsync(CatalogTestHelper.AdminEmail, CatalogTestHelper.AdminPassword);
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);
        var adminUser = await adminLogin.Content.ReadFromJsonAsync<UserDto>(JsonOptions);
        Assert.NotNull(adminUser);

        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب لاگ ادمین",
            price: 150000m,
            stockQuantity: 5);

        using var customer = admin.CreateSecondaryClient();
        const string customerEmail = "admin-orders-logging@example.com";
        const string password = "Customer123";
        var register = await customer.RegisterAsync("مشتری لاگ ادمین", customerEmail, password);
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);

        var addToCart = await customer.PostJsonAsync(
            "/api/v1/cart/items",
            new { bookId = book.Id, quantity = 1 });
        Assert.Equal(HttpStatusCode.OK, addToCart.StatusCode);

        var createResponse = await customer.PostJsonAsync("/api/v1/orders");
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var order = await createResponse.Content.ReadFromJsonAsync<OrderDetailsDto>(JsonOptions);
        Assert.NotNull(order);

        var statusResponse = await admin.PatchJsonAsync(
            $"/api/v1/admin/orders/{order!.Id}/status",
            new { status = "Confirmed", note = "تایید توسط مدیر" });
        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);

        var messages = loggerProvider.Messages;
        Assert.Contains(messages, message =>
            message.Contains($"Order {order.Id} status changed", StringComparison.Ordinal) &&
            message.Contains("Pending", StringComparison.Ordinal) &&
            message.Contains("Confirmed", StringComparison.Ordinal) &&
            message.Contains(adminUser!.Id, StringComparison.Ordinal));
        Assert.DoesNotContain(messages, message => message.Contains(password, StringComparison.Ordinal));
        Assert.DoesNotContain(messages, message => message.Contains(customerEmail, StringComparison.Ordinal));
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
