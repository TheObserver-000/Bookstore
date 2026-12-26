using Bookstore.Application.Interfaces;
using Bookstore.Infrastructure;
using Bookstore.Infrastructure.Data;
using Bookstore.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bookstore.IntegrationTests;

public class ProviderSelectionTests
{
    private static ServiceProvider BuildServiceProvider(Dictionary<string, string?> settings)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
        services.AddInfrastructure(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void SqliteProvider_ResolvesContextsAndIdentityServices()
    {
        using var provider = BuildServiceProvider(new Dictionary<string, string?>
        {
            ["Database:Provider"] = "Sqlite",
            ["ConnectionStrings:Sqlite"] = "Data Source=:memory:"
        });
        using var scope = provider.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
        var concrete = scope.ServiceProvider.GetRequiredService<BookstoreDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        Assert.IsType<SqliteBookstoreDbContext>(context);
        Assert.Same(context, concrete);
        Assert.NotNull(userManager);
    }

    [Fact]
    public void MySqlProvider_ResolvesContextsWithoutConnecting()
    {
        using var provider = BuildServiceProvider(new Dictionary<string, string?>
        {
            ["Database:Provider"] = "MySql",
            ["ConnectionStrings:MySql"] = "Server=localhost;Port=3306;Database=bookstore_test;User=test;Password=test;"
        });
        using var scope = provider.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();
        var concrete = scope.ServiceProvider.GetRequiredService<BookstoreDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        Assert.IsType<MySqlBookstoreDbContext>(context);
        Assert.Same(context, concrete);
        Assert.NotNull(userManager);
    }

    [Fact]
    public void ProviderSelection_IsCaseInsensitive()
    {
        using var provider = BuildServiceProvider(new Dictionary<string, string?>
        {
            ["Database:Provider"] = "sqlite",
            ["ConnectionStrings:Sqlite"] = "Data Source=:memory:"
        });
        using var scope = provider.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<IBookstoreDbContext>();

        Assert.IsType<SqliteBookstoreDbContext>(context);
    }

    [Theory]
    [InlineData("Postgres")]
    [InlineData("MongoDb")]
    [InlineData("Oracle")]
    public void InvalidProvider_FailsClearly(string providerName)
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            BuildServiceProvider(new Dictionary<string, string?>
            {
                ["Database:Provider"] = providerName,
                ["ConnectionStrings:Sqlite"] = "Data Source=:memory:"
            }));

        Assert.Contains("Unsupported database provider", exception.Message);
        Assert.Contains(providerName, exception.Message);
    }

    [Fact]
    public void MissingProvider_FailsClearly()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            BuildServiceProvider(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Sqlite"] = "Data Source=:memory:"
            }));

        Assert.Contains("Database provider is not configured", exception.Message);
    }

    [Fact]
    public void SqliteProvider_MissingConnectionString_FailsClearly()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            BuildServiceProvider(new Dictionary<string, string?>
            {
                ["Database:Provider"] = "Sqlite",
                ["ConnectionStrings:Sqlite"] = ""
            }));

        Assert.Contains("ConnectionStrings:Sqlite", exception.Message);
    }

    [Fact]
    public void MySqlProvider_MissingConnectionString_FailsClearly()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            BuildServiceProvider(new Dictionary<string, string?>
            {
                ["Database:Provider"] = "MySql",
                ["ConnectionStrings:MySql"] = ""
            }));

        Assert.Contains("ConnectionStrings:MySql", exception.Message);
    }
}
