using UserManagement.Domain.Entities;

namespace UserManagement.Domain.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id);
    Task<User?> GetByEmailAsync(string normalizedEmail);
    Task<User?> GetByUsernameAsync(string username);
    Task<User?> GetByPhoneAsync(string phone);
    Task AddAsync(User user);
    Task UpdateAsync(User user);
    Task<(IEnumerable<User> Users, long TotalCount)> SearchAsync(
        string? searchTerm, 
        string? status, 
        int page, 
        int pageSize, 
        string? sortBy, 
        bool sortDescending);
}
