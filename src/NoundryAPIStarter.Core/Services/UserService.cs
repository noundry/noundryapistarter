using System.Data;
using Microsoft.Extensions.Logging;
using Noundry.Guardian;
using Noundry.Tuxedo;
using Noundry.Tuxedo.Contrib;
using NoundryAPIStarter.Core.Interfaces;
using NoundryAPIStarter.Core.Models;

namespace NoundryAPIStarter.Core.Services;

public class UserService(IDbConnection db, ILogger<UserService> logger) : IUserService
{
    public async Task<User?> GetByIdAsync(Guid id)
    {
        Guard.Against.DefaultStruct(id);
        return await db.GetAsync<User>(id);
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        Guard.Against.NullOrWhiteSpace(email);
        return await db.QuerySingleOrDefaultAsync<User>(
            "SELECT * FROM users WHERE LOWER(email) = LOWER(@Email) LIMIT 1",
            new { Email = email });
    }

    public async Task<IEnumerable<User>> GetAllAsync(int page = 1, int pageSize = 20)
    {
        Guard.Against.NegativeOrZero(page);
        Guard.Against.NegativeOrZero(pageSize);

        var offset = (page - 1) * pageSize;
        return await db.QueryAsync<User>(
            "SELECT * FROM users WHERE is_active = true ORDER BY created_at DESC LIMIT @PageSize OFFSET @Offset",
            new { PageSize = pageSize, Offset = offset });
    }

    public async Task<int> GetTotalCountAsync()
    {
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM users WHERE is_active = true");
    }

    public async Task<User> CreateAsync(User user, string? password = null)
    {
        Guard.Against.Null(user);
        Guard.Against.NullOrWhiteSpace(user.Email);

        user.Id = Guid.NewGuid();
        user.Email = user.Email.ToLowerInvariant();
        user.CreatedAt = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(password))
        {
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
        }

        await db.InsertAsync(user);
        logger.LogInformation("Created user {Email} with role {Role}", user.Email, user.Role);
        return user;
    }

    public async Task<User> UpdateAsync(User user)
    {
        Guard.Against.Null(user);
        Guard.Against.DefaultStruct(user.Id);

        user.UpdatedAt = DateTime.UtcNow;
        await db.UpdateAsync(user);
        return user;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        Guard.Against.DefaultStruct(id);
        var user = await db.GetAsync<User>(id);
        if (user == null) return false;

        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;
        await db.UpdateAsync(user);
        logger.LogInformation("Soft-deleted user {UserId}", id);
        return true;
    }

    public async Task<User?> ValidateCredentialsAsync(string email, string password)
    {
        Guard.Against.NullOrWhiteSpace(email);
        Guard.Against.NullOrWhiteSpace(password);

        var user = await GetByEmailAsync(email);

        if (user is not { PasswordHash: not null } ||
            !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            return null;

        return user;
    }

    public async Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        Guard.Against.DefaultStruct(userId);
        Guard.Against.NullOrWhiteSpace(currentPassword);
        Guard.Against.NullOrWhiteSpace(newPassword);

        var user = await GetByIdAsync(userId);
        if (user == null) return false;

        if (!string.IsNullOrEmpty(user.PasswordHash) &&
            !BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash))
            return false;

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await db.UpdateAsync(user);
        return true;
    }
}
