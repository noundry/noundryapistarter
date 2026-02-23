using NoundryAPIStarter.Core.Models;

namespace NoundryAPIStarter.Core.Interfaces;

public interface IUserService
{
    Task<User?> GetByIdAsync(Guid id);
    Task<User?> GetByEmailAsync(string email);
    Task<IEnumerable<User>> GetAllAsync(int page = 1, int pageSize = 20);
    Task<int> GetTotalCountAsync();
    Task<User> CreateAsync(User user, string? password = null);
    Task<User> UpdateAsync(User user);
    Task<bool> DeleteAsync(Guid id);
    Task<User?> ValidateCredentialsAsync(string email, string password);
    Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword);
}
