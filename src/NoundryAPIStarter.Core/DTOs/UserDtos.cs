namespace NoundryAPIStarter.Core.DTOs;

public record UserCreateDto(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string Role = "User");

public record UserUpdateDto(
    string? FirstName = null,
    string? LastName = null,
    string? Role = null);

public record UserSummaryDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string FullName,
    string Role,
    bool IsActive,
    DateTime CreatedAt);
