using Microsoft.AspNetCore.Identity;

namespace Bookstore.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}
