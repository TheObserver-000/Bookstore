namespace Bookstore.Application.DTOs.Auth;

public sealed record UserDto(string Id, string FullName, string Email, string[] Roles);
