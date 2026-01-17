using UserManagement.Application.Common.Models;
using UserManagement.Application.Users;
using UserManagement.Domain.Enums;

namespace UserManagement.Application.Common.Interfaces;

public interface IUserService
{
    // Registration
    Task<Result<Guid>> RegisterAsync(
        string username,
        string email,
        string phone,
        string fullName,
        string password,
        DateTime? dateOfBirth,
        int termsVersion,
        int privacyPolicyVersion,
        bool marketingOptIn,
        string ipAddress,
        string deviceIdentifier);

    // Profile Management
    Task<Result<UserProfileDto>> GetProfileAsync(Guid userId);
    Task<Result<bool>> UpdateProfileAsync(Guid userId, string fullName, DateTime? dateOfBirth, int version);
    
    // Security
    Task<Result<bool>> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword);
    Task<Result<bool>> UpdateStatusAsync(Guid userId, UserStatus newStatus, string reason);
    
    // Roles
    Task<Result<bool>> AssignRoleAsync(Guid userId, string role);
    
    // Query
    Task<Result<PagedList<UserProfileDto>>> SearchAsync(
        string? searchTerm,
        string? status,
        int page,
        int pageSize,
        string? sortBy,
        bool sortDescending);
}
