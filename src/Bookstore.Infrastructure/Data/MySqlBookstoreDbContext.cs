using Microsoft.EntityFrameworkCore;

namespace Bookstore.Infrastructure.Data;

public class MySqlBookstoreDbContext : BookstoreDbContext
{
    public MySqlBookstoreDbContext(DbContextOptions<MySqlBookstoreDbContext> options) : base(options)
    {
    }
}
