using UserManagement.Domain.Enums;

namespace UserManagement.Application.Users;

public record RegisterUserRequest(
    string Username,
    string Email,
    string Phone,
    string FullName,
    string Password,
    DateTime? DateOfBirth,
    int TermsVersion,
    int PrivacyPolicyVersion,
    bool MarketingOptIn,
    string IpAddress,
    string DeviceIdentifier);

public record UpdateUserProfileRequest(
    Guid UserId,
    string FullName,
    DateTime? DateOfBirth,
    int Version);

public record ChangePasswordRequest(
    Guid UserId,
    string CurrentPassword,
    string NewPassword);

public record UpdateUserStatusRequest(
    Guid UserId,
    UserStatus NewStatus,
    string Reason);

public record AssignRoleRequest(Guid UserId, string Role);

public record SearchUsersRequest(
    string? SearchTerm = null,
    string? Status = null,
    int Page = 1,
    int PageSize = 10,
    string? SortBy = null,
    bool SortDescending = false);

public record UserProfileDto(
    Guid Id,
    string Username,
    string Email,
    string Phone,
    string FullName,
    DateTime? DateOfBirth,
    string Status,
    List<string> Roles);

public record PagedList<T>(IEnumerable<T> Items, long TotalCount, int Page, int PageSize);
