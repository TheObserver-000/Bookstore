using Bookstore.Domain.Entities;
using Bookstore.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Bookstore.Infrastructure.Identity;

public class DatabaseInitializer : IHostedService
{
    private static readonly string[] RoleNames = ["Customer", "Admin"];
    private static readonly string[] SampleCategoryNames = ["رمان", "شعر", "تاریخ", "کودک و نوجوان"];

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        IHostEnvironment environment,
        ILogger<DatabaseInitializer> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var services = scope.ServiceProvider;
        var dbContext = services.GetRequiredService<BookstoreDbContext>();

        if (_configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
        {
            _logger.LogInformation("Applying database migrations for {DbContext}.", dbContext.GetType().Name);
            await dbContext.Database.MigrateAsync(cancellationToken);
        }

        await SeedRolesAsync(services);
        await SeedAdminAsync(services);

        if (_environment.IsDevelopment() && _configuration.GetValue<bool>("SeedData:Enabled"))
        {
            await SeedDevelopmentCatalogAsync(dbContext, cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task SeedRolesAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var roleName in RoleNames)
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to create role '{roleName}': {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
        }
    }

    private async Task SeedAdminAsync(IServiceProvider services)
    {
        var email = _configuration["Admin:Email"];
        var password = _configuration["Admin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            if (!string.IsNullOrWhiteSpace(email) || !string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning(
                    "Admin seeding skipped because both 'Admin:Email' and 'Admin:Password' must be configured.");
            }

            return;
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            _logger.LogInformation("Admin user already exists; skipping admin seeding.");
            return;
        }

        var fullName = _configuration["Admin:FullName"];
        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = string.IsNullOrWhiteSpace(fullName) ? "مدیر فروشگاه" : fullName.Trim()
        };

        var createResult = await userManager.CreateAsync(admin, password);
        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to create admin user: {string.Join(", ", createResult.Errors.Select(e => e.Description))}");
        }

        var roleResult = await userManager.AddToRoleAsync(admin, "Admin");
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to assign the Admin role: {string.Join(", ", roleResult.Errors.Select(e => e.Description))}");
        }

        _logger.LogInformation("Seeded admin user {AdminEmail}.", email);
    }

    private async Task SeedDevelopmentCatalogAsync(BookstoreDbContext dbContext, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var categoriesAdded = false;

        foreach (var categoryName in SampleCategoryNames)
        {
            if (await dbContext.Categories.AnyAsync(c => c.Name == categoryName, cancellationToken))
            {
                continue;
            }

            dbContext.Categories.Add(new Category
            {
                Name = categoryName,
                IsActive = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });
            categoriesAdded = true;
        }

        if (categoriesAdded)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (await dbContext.Books.AnyAsync(cancellationToken))
        {
            return;
        }

        var categories = await dbContext.Categories
            .Where(c => SampleCategoryNames.Contains(c.Name))
            .ToDictionaryAsync(c => c.Name, cancellationToken);

        var books = new[]
        {
            CreateBook("کلیدر", "محمود دولت‌آبادی", categories["رمان"], 450000m, 8,
                "رمانی بلند و ماندگار از زندگی مردم خراسان و داستان گل‌محمد.", now),
            CreateBook("سووشون", "سیمین دانشور", categories["رمان"], 320000m, 10,
                "نخستین رمان فارسی نوشته‌شده توسط یک نویسنده زن، روایت شیراز در دوره اشغال.", now),
            CreateBook("دیوان حافظ", "حافظ شیرازی", categories["شعر"], 280000m, 15,
                "مجموعه غزل‌های خواجه شمس‌الدین محمد حافظ شیرازی.", now),
            CreateBook("شاهنامه (گزیده)", "ابوالقاسم فردوسی", categories["شعر"], 350000m, 7,
                "گزیده‌ای از حماسه بزرگ ملی ایران با داستان‌های رستم و سهراب و سیاوش.", now),
            CreateBook("تاریخ بیهقی", "ابوالفضل بیهقی", categories["تاریخ"], 300000m, 6,
                "تاریخ دوره غزنویان با نثری فاخر و روایتی از پادشاهی مسعود غزنوی.", now),
            CreateBook("تاریخ ایران باستان", "حسن پیرنیا", categories["تاریخ"], 420000m, 5,
                "مروری بر تاریخ ایران از دوران پیش از تاریخ تا پایان ساسانیان.", now),
            CreateBook("قصه‌های خوب برای بچه‌های خوب", "مهدی آذر یزدی", categories["کودک و نوجوان"], 220000m, 20,
                "بازآفرینی داستان‌های کهن فارسی برای کودکان و نوجوانان.", now),
            CreateBook("ماهی سیاه کوچولو", "صمد بهرنگی", categories["کودک و نوجوان"], 150000m, 18,
                "داستان ماهی کوچکی که برای دیدن دنیای بیرون از رودخانه راهی سفر می‌شود.", now)
        };

        dbContext.Books.AddRange(books);
        await dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Seeded {BookCount} sample books for development.", books.Length);
    }

    private static Book CreateBook(
        string title,
        string author,
        Category category,
        decimal price,
        int stockQuantity,
        string description,
        DateTime now)
    {
        return new Book
        {
            Title = title,
            Author = author,
            Description = description,
            Price = price,
            CategoryId = category.Id,
            StockQuantity = stockQuantity,
            CoverImagePath = null,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }
}
