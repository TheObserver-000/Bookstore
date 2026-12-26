using Bookstore.Application.Common.Exceptions;
using Bookstore.Application.DTOs.Auth;
using Bookstore.Application.Interfaces;
using Bookstore.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Bookstore.Infrastructure.Services;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _logger = logger;
    }

    public async Task<UserDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var fullName = request.FullName.Trim();
        var email = request.Email.Trim();

        if (fullName.Length == 0 || fullName.Length > 150)
        {
            throw new ValidationException("fullName", "Full name must be between 2 and 150 characters.");
        }

        if (email.Length == 0 || email.Length > 256)
        {
            throw new ValidationException("email", "A valid email address is required.");
        }

        var existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            _logger.LogWarning("Registration failed because the email is already registered.");
            throw new ConflictException("An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            if (createResult.Errors.Any(error =>
                    error.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                _logger.LogWarning("Registration failed because the email is already registered.");
                throw new ConflictException("An account with this email already exists.");
            }

            _logger.LogWarning(
                "Registration failed for validation reasons: {ErrorCodes}.",
                string.Join(", ", createResult.Errors.Select(error => error.Code)));
            throw new ValidationException(MapIdentityErrors(createResult.Errors));
        }

        var roleResult = await _userManager.AddToRoleAsync(user, "Customer");
        if (!roleResult.Succeeded)
        {
            _logger.LogError(
                "Failed to assign the Customer role to a newly registered user: {ErrorCodes}.",
                string.Join(", ", roleResult.Errors.Select(error => error.Code)));
            throw new InvalidOperationException("Failed to assign the Customer role.");
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        _logger.LogInformation("Registered and signed in user {UserId}.", user.Id);
        return await MapUserDtoAsync(user);
    }

    public async Task<UserDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);

        if (user is null)
        {
            _logger.LogWarning("Failed login attempt for {Email}.", email);
            throw new UnauthorizedException("Invalid email or password.");
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            request.Password,
            request.RememberMe,
            lockoutOnFailure: false);

        if (!result.Succeeded)
        {
            _logger.LogWarning("Failed login attempt for {Email}.", email);
            throw new UnauthorizedException("Invalid email or password.");
        }

        _logger.LogInformation("User {UserId} signed in.", user.Id);
        return await MapUserDtoAsync(user);
    }

    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        await _signInManager.SignOutAsync();
        _logger.LogInformation("User signed out.");
    }

    public async Task<UserDto?> GetCurrentUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        return user is null ? null : await MapUserDtoAsync(user);
    }

    public async Task<IReadOnlyDictionary<string, UserDto>> GetUsersAsync(
        IEnumerable<string> userIds,
        CancellationToken cancellationToken = default)
    {
        var users = new Dictionary<string, UserDto>(StringComparer.Ordinal);
        foreach (var userId in userIds
                     .Where(id => !string.IsNullOrWhiteSpace(id))
                     .Distinct(StringComparer.Ordinal))
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is not null)
            {
                users[userId] = await MapUserDtoAsync(user);
            }
        }

        return users;
    }

    public async Task<int> CountUsersInRoleAsync(
        string roleName,
        CancellationToken cancellationToken = default)
    {
        var users = await _userManager.GetUsersInRoleAsync(roleName);
        return users.Count;
    }

    private async Task<UserDto> MapUserDtoAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        return new UserDto(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            roles.ToArray());
    }

    private static Dictionary<string, string[]> MapIdentityErrors(IEnumerable<IdentityError> errors)
    {
        return errors
            .GroupBy(error =>
                error.Code.Contains("Password", StringComparison.Ordinal)
                    ? "password"
                    : error.Code.Contains("Email", StringComparison.Ordinal) ||
                      error.Code.Contains("UserName", StringComparison.Ordinal)
                        ? "email"
                        : "general")
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.Description).ToArray(),
                StringComparer.OrdinalIgnoreCase);
    }
}
