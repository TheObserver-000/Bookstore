using Bookstore.Infrastructure.Data;
using Bookstore.Infrastructure.Identity;
using Bookstore.Application.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bookstore.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["Database:Provider"];
        if (string.IsNullOrWhiteSpace(provider))
        {
            throw new InvalidOperationException(
                "Database provider is not configured. Set 'Database:Provider' to 'Sqlite' or 'MySql'.");
        }

        if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            var connectionString = configuration.GetConnectionString("Sqlite");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Connection string 'ConnectionStrings:Sqlite' is required for the SQLite provider.");
            }

            services.AddDbContext<SqliteBookstoreDbContext>(options => options.UseSqlite(connectionString));
            services.AddScoped<BookstoreDbContext>(sp => sp.GetRequiredService<SqliteBookstoreDbContext>());
            services.AddScoped<IBookstoreDbContext>(sp => sp.GetRequiredService<SqliteBookstoreDbContext>());
            services.AddIdentityCore<ApplicationUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<SqliteBookstoreDbContext>();
        }
        else if (provider.Equals("MySql", StringComparison.OrdinalIgnoreCase))
        {
            var connectionString = configuration.GetConnectionString("MySql");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Connection string 'ConnectionStrings:MySql' is required for the MySQL provider.");
            }

            services.AddDbContext<MySqlBookstoreDbContext>(options => options.UseMySQL(connectionString));
            services.AddScoped<BookstoreDbContext>(sp => sp.GetRequiredService<MySqlBookstoreDbContext>());
            services.AddScoped<IBookstoreDbContext>(sp => sp.GetRequiredService<MySqlBookstoreDbContext>());
            services.AddIdentityCore<ApplicationUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<MySqlBookstoreDbContext>();
        }
        else
        {
            throw new InvalidOperationException(
                $"Unsupported database provider '{provider}'. Supported values are 'Sqlite' and 'MySql'.");
        }

        services.AddHostedService<DatabaseInitializer>();

        return services;
    }
}
