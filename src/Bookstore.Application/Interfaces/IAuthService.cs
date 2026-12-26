using Bookstore.Application.DTOs.Auth;

namespace Bookstore.Application.Interfaces;

public interface IAuthService
{
    Task<UserDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<UserDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task LogoutAsync(CancellationToken cancellationToken = default);
    Task<UserDto?> GetCurrentUserAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<string, UserDto>> GetUsersAsync(
        IEnumerable<string> userIds,
        CancellationToken cancellationToken = default);
    Task<int> CountUsersInRoleAsync(string roleName, CancellationToken cancellationToken = default);
}
