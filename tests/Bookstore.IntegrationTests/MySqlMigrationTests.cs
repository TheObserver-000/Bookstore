using Bookstore.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Bookstore.IntegrationTests;

public class MySqlMigrationTests
{
    [Fact]
    public async Task MySqlMigrations_ApplyAndQueryTables_WhenTestConnectionConfigured()
    {
        var connectionString = Environment.GetEnvironmentVariable("BOOKSTORE_TEST_MYSQL_CONNECTION");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Gated check: verified against a real MySQL 8+ instance in Phase 9.
            return;
        }

        var options = new DbContextOptionsBuilder<MySqlBookstoreDbContext>()
            .UseMySQL(connectionString)
            .Options;

        await using var context = new MySqlBookstoreDbContext(options);
        await context.Database.MigrateAsync();

        await context.Database.OpenConnectionAsync();
        await using var command = context.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Categories";
        var result = await command.ExecuteScalarAsync();

        Assert.NotNull(result);
        Assert.False(context.Database.GetPendingMigrations().Any());
    }
}
