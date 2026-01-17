using UserManagement.Application.Common.Interfaces;
using UserManagement.Application.Common.Models;
using UserManagement.Application.Users;
using UserManagement.Domain.Entities;
using UserManagement.Domain.Enums;
using UserManagement.Domain.Repositories;
using UserManagement.Domain.ValueObjects;

namespace UserManagement.Application.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUserContext _currentUser;

    public UserService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ICurrentUserContext currentUser)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _currentUser = currentUser;
    }

    public async Task<Result<Guid>> RegisterAsync(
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
        string deviceIdentifier)
    {
        var existingEmail = await _userRepository.GetByEmailAsync(new Email(email).NormalizedValue);
        if (existingEmail != null) return Result<Guid>.Failure("Email already registered");

        var existingUsername = await _userRepository.GetByUsernameAsync(username);
        if (existingUsername != null) return Result<Guid>.Failure("Username already taken");

        var existingPhone = await _userRepository.GetByPhoneAsync(new Phone(phone).Value);
        if (existingPhone != null) return Result<Guid>.Failure("Phone number already registered");

        try
        {
            var emailVo = new Email(email);
            var phoneVo = new Phone(phone);
            var fullNameVo = new FullName(fullName);
            var passwordHashVo = new PasswordHash(_passwordHasher.Hash(password));
            var consent = new ConsentInfo(termsVersion, privacyPolicyVersion, marketingOptIn, DateTime.UtcNow);

            var user = new User(
                username,
                emailVo,
                phoneVo,
                fullNameVo,
                passwordHashVo,
                dateOfBirth,
                consent,
                ipAddress,
                deviceIdentifier);

            await _userRepository.AddAsync(user);
            return Result<Guid>.Success(user.Id);
        }
        catch (ArgumentException ex)
        {
            return Result<Guid>.Failure(ex.Message);
        }
    }

    public async Task<Result<UserProfileDto>> GetProfileAsync(Guid userId)
    {
        if (_currentUser.UserId != userId && !_currentUser.IsInRole("Admin"))
            return Result<UserProfileDto>.Failure("Unauthorized access to profile");

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null) return Result<UserProfileDto>.Failure("User not found");

        var email = user.Email.Value;
        var phone = user.Phone.Value;

        if (_currentUser.UserId != userId)
        {
            email = MaskEmail(email);
            phone = MaskPhone(phone);
        }

        var dto = new UserProfileDto(
            user.Id,
            user.Username,
            email,
            phone,
            user.FullName.Value,
            user.DateOfBirth,
            user.Status.ToString(),
            user.Roles.ToList()
        );

        return Result<UserProfileDto>.Success(dto);
    }

    public async Task<Result<bool>> UpdateProfileAsync(Guid userId, string fullName, DateTime? dateOfBirth, int version)
    {
        if (_currentUser.UserId != userId && !_currentUser.IsInRole("Admin"))
            return Result<bool>.Failure("Unauthorized");

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null) return Result<bool>.Failure("User not found");

        if (user.Version != version)
            return Result<bool>.Failure("Conflict: Information has been updated by another process.");

        try 
        {
            user.UpdateProfile(new FullName(fullName), dateOfBirth, _currentUser.Username ?? "System");
            await _userRepository.UpdateAsync(user);
            return Result<bool>.Success(true);
        }
        catch (ArgumentException ex)
        {
            return Result<bool>.Failure(ex.Message);
        }
    }

    public async Task<Result<bool>> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        if (_currentUser.UserId != userId && !_currentUser.IsInRole("Admin"))
            return Result<bool>.Failure("Unauthorized");

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null) return Result<bool>.Failure("User not found");

        if (!_passwordHasher.Verify(currentPassword, user.PasswordHash.Value))
        {
            user.IncrementFailedAccess();
            await _userRepository.UpdateAsync(user);
            return Result<bool>.Failure("Incorrect current password");
        }

        foreach (var oldHash in user.PasswordHistory)
        {
            if (_passwordHasher.Verify(newPassword, oldHash))
                return Result<bool>.Failure("Cannot use a previously used password");
        }

        user.ChangePassword(new PasswordHash(_passwordHasher.Hash(newPassword)), _currentUser.Username ?? "User");
        user.ResetFailedAccess();
        
        await _userRepository.UpdateAsync(user);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> UpdateStatusAsync(Guid userId, UserStatus newStatus, string reason)
    {
        if (!_currentUser.IsInRole("Admin") && !_currentUser.Roles.Contains("UserStatusManage"))
            return Result<bool>.Failure("Unauthorized");

        if (string.IsNullOrWhiteSpace(reason))
            return Result<bool>.Failure("Reason is required");

        if (_currentUser.UserId == userId && newStatus == UserStatus.Deactivated)
             return Result<bool>.Failure("You cannot deactivate your own account");

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null) return Result<bool>.Failure("User not found");

        switch (newStatus)
        {
            case UserStatus.Deactivated: user.Deactivate(reason, _currentUser.Username ?? "System"); break;
            case UserStatus.Active: user.Activate(_currentUser.Username ?? "System"); break;
            case UserStatus.Locked: user.Lock(); break;
            default: return Result<bool>.Failure("Invalid status transition");
        }

        await _userRepository.UpdateAsync(user);
        return Result<bool>.Success(true);
    }

    public async Task<Result<bool>> AssignRoleAsync(Guid userId, string role)
    {
        if (!_currentUser.IsInRole("Admin") && !_currentUser.Roles.Contains("RoleManage"))
            return Result<bool>.Failure("Unauthorized");

        if (role == "Admin" && !_currentUser.IsInRole("Admin"))
             return Result<bool>.Failure("Cannot assign Admin role if you are not an Admin");

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null) return Result<bool>.Failure("User not found");

        if (role == "Auditor" && user.Roles.Contains("Cashier")) return Result<bool>.Failure("Mutual exclusion error");
        if (role == "Cashier" && user.Roles.Contains("Auditor")) return Result<bool>.Failure("Mutual exclusion error");

        user.AssignRole(role);
        await _userRepository.UpdateAsync(user);
        return Result<bool>.Success(true);
    }

    public async Task<Result<PagedList<UserProfileDto>>> SearchAsync(
        string? searchTerm,
        string? status,
        int page,
        int pageSize,
        string? sortBy,
        bool sortDescending)
    {
        if (!_currentUser.IsInRole("Admin") && !_currentUser.IsInRole("UserRead"))
            return Result<PagedList<UserProfileDto>>.Failure("Unauthorized");

        pageSize = pageSize > 50 ? 50 : pageSize;

        var (users, totalCount) = await _userRepository.SearchAsync(searchTerm, status, page, pageSize, sortBy, sortDescending);

        var dtos = users.Select(user => new UserProfileDto(
            user.Id,
            user.Username,
            MaskEmail(user.Email.Value),
            MaskPhone(user.Phone.Value),
            user.FullName.Value,
            user.DateOfBirth,
            user.Status.ToString(),
            user.Roles.ToList()
        ));

        return Result<PagedList<UserProfileDto>>.Success(new PagedList<UserProfileDto>(dtos, totalCount, page, pageSize));
    }

    private string MaskEmail(string email)
    {
        var parts = email.Split('@');
        return $"{parts[0][0]}***@{parts[1]}";
    }

    private string MaskPhone(string phone)
    {
        return $"{phone.Substring(0, 4)}****{phone.Substring(phone.Length - 2)}";
    }
}
