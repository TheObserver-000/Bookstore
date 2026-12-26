using Bookstore.Application.Interfaces;
using Bookstore.Domain.Entities;
using Bookstore.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Bookstore.IntegrationTests;

public class DatabaseInitializerTests
{
    [Fact]
    public async Task SqliteMigrationAndSeed_CreatesRolesAdminAndSampleCatalog_Idempotently()
    {
        using var factory = new TestAppFactory("Development", new Dictionary<string, string?>
        {
            ["Database:ApplyMigrationsOnStartup"] = "true",
            ["SeedData:Enabled"] = "true",
            ["Admin:Email"] = "admin@bookstore.test",
            ["Admin:Password"] = "AdminPass123!",
            ["Admin:FullName"] = "مدیر آزمون"
        });

        using var client = factory.CreateClient();
        var healthResponse = await client.GetAsync("/api/v1/health");
        healthResponse.EnsureSuccessStatusCode();

        int bookId;
        int categoryId;
        int initialBookCount;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();

            Assert.Equal(4, await db.Categories.CountAsync());
            initialBookCount = await db.Books.CountAsync();
            Assert.InRange(initialBookCount, 6, 8);

            var category = await db.Categories.SingleAsync(c => c.Name == "رمان");
            categoryId = category.Id;

            var book = await db.Books.Include(b => b.Category).FirstAsync(b => b.CategoryId == categoryId);
            bookId = book.Id;
            Assert.True(book.Price > 0m);
            Assert.True(book.StockQuantity >= 0);
            Assert.Equal("رمان", book.Category!.Name);
            Assert.True(book.IsActive);

            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            Assert.True(await roleManager.RoleExistsAsync("Customer"));
            Assert.True(await roleManager.RoleExistsAsync("Admin"));

            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var admin = await userManager.FindByEmailAsync("admin@bookstore.test");
            Assert.NotNull(admin);
            Assert.Equal("مدیر آزمون", admin!.FullName);
            Assert.True(await userManager.IsInRoleAsync(admin, "Admin"));
        }

        // Persistence round-trip through a fresh scope/context.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();

            var persistedCategory = await db.Categories.SingleAsync(c => c.Id == categoryId);
            var persistedBook = await db.Books.SingleAsync(b => b.Id == bookId);

            Assert.Equal("رمان", persistedCategory.Name);
            Assert.Equal(categoryId, persistedBook.CategoryId);
            Assert.True(persistedBook.Price > 0m);
        }

        // Running seed again must not duplicate roles, admin, categories, or books.
        using (var scope = factory.Services.CreateScope())
        {
            var initializer = scope.ServiceProvider
                .GetServices<IHostedService>()
                .OfType<DatabaseInitializer>()
                .Single();
            await initializer.StartAsync(CancellationToken.None);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();

            Assert.Equal(4, await db.Categories.CountAsync());
            Assert.Equal(initialBookCount, await db.Books.CountAsync());

            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.Equal(1, await userManager.Users.CountAsync());
        }
    }

    [Fact]
    public async Task SeedDataDisabled_SeedsRolesOnly_AndPartialAdminConfigIsSkipped()
    {
        using var factory = new TestAppFactory("Development", new Dictionary<string, string?>
        {
            ["Database:ApplyMigrationsOnStartup"] = "true",
            ["SeedData:Enabled"] = "false",
            ["Admin:Email"] = "incomplete-admin@bookstore.test"
        });

        using var client = factory.CreateClient();
        var healthResponse = await client.GetAsync("/api/v1/health");
        healthResponse.EnsureSuccessStatusCode();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();

        Assert.Equal(0, await db.Categories.CountAsync());
        Assert.Equal(0, await db.Books.CountAsync());

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        Assert.True(await roleManager.RoleExistsAsync("Customer"));
        Assert.True(await roleManager.RoleExistsAsync("Admin"));

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Equal(0, await userManager.Users.CountAsync());
    }

    [Fact]
    public async Task ProductionEnvironment_SeedsRolesAndAdmin_ButNotSampleCatalog()
    {
        using var factory = new TestAppFactory("Production", new Dictionary<string, string?>
        {
            ["Database:ApplyMigrationsOnStartup"] = "true",
            ["SeedData:Enabled"] = "true",
            ["Admin:Email"] = "prod-admin@bookstore.test",
            ["Admin:Password"] = "ProdPass123!"
        });

        using var client = factory.CreateClient();
        var healthResponse = await client.GetAsync("/api/v1/health");
        healthResponse.EnsureSuccessStatusCode();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();

        Assert.Equal(0, await db.Categories.CountAsync());
        Assert.Equal(0, await db.Books.CountAsync());

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync("prod-admin@bookstore.test");
        Assert.NotNull(admin);
        Assert.Equal("مدیر فروشگاه", admin!.FullName);
        Assert.True(await userManager.IsInRoleAsync(admin, "Admin"));
    }
}
