using Microsoft.EntityFrameworkCore;

namespace Bookstore.Infrastructure.Data;

public class SqliteBookstoreDbContext : BookstoreDbContext
{
    public SqliteBookstoreDbContext(DbContextOptions<SqliteBookstoreDbContext> options) : base(options)
    {
    }
}
