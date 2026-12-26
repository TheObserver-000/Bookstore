using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bookstore.Application.DTOs.Auth;
using Bookstore.Application.DTOs.Orders;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace Bookstore.IntegrationTests;

public class OrderLoggingTests
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    [Fact]
    public async Task OrderCreationAndCancellation_AreLogged_WithoutSensitiveData()
    {
        var loggerProvider = new CapturingLoggerProvider();
        using var admin = AuthTestClient.Create(
            adminEmail: CatalogTestHelper.AdminEmail,
            adminPassword: CatalogTestHelper.AdminPassword,
            configureWebHost: builder => builder.ConfigureLogging(
                logging => logging.AddProvider(loggerProvider)));

        var adminLogin = await admin.LoginAsync(CatalogTestHelper.AdminEmail, CatalogTestHelper.AdminPassword);
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);

        var category = await CatalogTestHelper.CreateCategoryAsync(admin, "رمان");
        var book = await CatalogTestHelper.CreateBookAsync(
            admin,
            category.Id,
            title: "کتاب ثبت لاگ",
            price: 150000m,
            stockQuantity: 5);

        using var customer = admin.CreateSecondaryClient();
        const string email = "orders-logging@example.com";
        const string password = "Customer123";
        var register = await customer.RegisterAsync("مشتری لاگ", email, password);
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);
        var user = await register.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(user);

        var addToCart = await customer.PostJsonAsync(
            "/api/v1/cart/items",
            new { bookId = book.Id, quantity = 1 });
        Assert.Equal(HttpStatusCode.OK, addToCart.StatusCode);

        var createResponse = await customer.PostJsonAsync("/api/v1/orders");
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var order = await createResponse.Content.ReadFromJsonAsync<OrderDetailsDto>(JsonOptions);
        Assert.NotNull(order);

        var cancelResponse = await customer.PostJsonAsync($"/api/v1/orders/{order!.Id}/cancel");
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);

        var messages = loggerProvider.Messages;
        Assert.Contains(messages, message =>
            message.Contains($"Order {order.Id} created", StringComparison.Ordinal) &&
            message.Contains(user!.Id, StringComparison.Ordinal) &&
            message.Contains("Pending", StringComparison.Ordinal));
        Assert.Contains(messages, message =>
            message.Contains($"Order {order.Id} status changed", StringComparison.Ordinal) &&
            message.Contains("Pending", StringComparison.Ordinal) &&
            message.Contains("Cancelled", StringComparison.Ordinal) &&
            message.Contains(user!.Id, StringComparison.Ordinal));
        Assert.DoesNotContain(messages, message => message.Contains(password, StringComparison.Ordinal));
        Assert.DoesNotContain(messages, message => message.Contains(email, StringComparison.Ordinal));
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
