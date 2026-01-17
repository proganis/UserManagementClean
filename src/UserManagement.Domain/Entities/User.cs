using UserManagement.Domain.Enums;
using UserManagement.Domain.ValueObjects;

namespace UserManagement.Domain.Entities;

public class User
{
    public Guid Id { get; private set; }
    public string Username { get; private set; }
    public Email Email { get; private set; }
    public Phone Phone { get; private set; }
    public FullName FullName { get; private set; }
    public PasswordHash PasswordHash { get; private set; }
    public List<string> PasswordHistory { get; private set; } = new();
    public DateTime? DateOfBirth { get; private set; }
    public UserStatus Status { get; private set; }
    public int FailedAccessCount { get; private set; }
    public ICollection<string> Roles { get; private set; } = new List<string>();
    public AuditMetadata AuditMetadata { get; private set; }
    public ConsentInfo Consent { get; private set; }
    public int Version { get; private set; }

    // For MongoDB
    private User() { }

    public User(
        string username,
        Email email,
        Phone phone,
        FullName fullName,
        PasswordHash passwordHash,
        DateTime? dateOfBirth,
        ConsentInfo consent,
        string ipAddress,
        string deviceIdentifier)
    {
        Id = Guid.NewGuid();
        Username = username;
        Email = email;
        Phone = phone;
        FullName = fullName;
        PasswordHash = passwordHash;
        DateOfBirth = dateOfBirth;
        Status = UserStatus.PendingVerification; 
        Consent = consent;
        AuditMetadata = new AuditMetadata(DateTime.UtcNow, "System", ipAddress, deviceIdentifier);
        Version = 1;
        Roles = new List<string> { "User" };
    }

    public void UpdateProfile(FullName fullName, DateTime? dob, string actor)
    {
        FullName = fullName;
        DateOfBirth = dob;
        UpdateAudit(actor);
        Version++;
    }

    public void Lock()
    {
        Status = UserStatus.Locked;
        UpdateAudit("System");
    }

    public void Unlock()
    {
        Status = UserStatus.Active;
        FailedAccessCount = 0;
        UpdateAudit("Admin");
    }

    public void Deactivate(string reason, string actor)
    {
        Status = UserStatus.Deactivated;
        UpdateAudit(actor);
    }

    public void Activate(string actor)
    {
        Status = UserStatus.Active;
        UpdateAudit(actor);
    }

    public void IncrementFailedAccess()
    {
        FailedAccessCount++;
        if (FailedAccessCount >= 5)
        {
            Lock();
        }
    }

    public void ResetFailedAccess()
    {
        FailedAccessCount = 0;
    }

    public void ChangePassword(PasswordHash newPassword, string actor)
    {
        PasswordHistory.Add(PasswordHash.Value);
        if (PasswordHistory.Count > 5) PasswordHistory.RemoveAt(0);
        
        PasswordHash = newPassword;
        UpdateAudit(actor);
        Version++;
    }

    public void AssignRole(string role)
    {
        if (!Roles.Contains(role))
        {
            Roles.Add(role);
            Version++;
        }
    }

    public void RemoveRole(string role)
    {
        if (Roles.Contains(role))
        {
            Roles.Remove(role);
            Version++;
        }
    }

    private void UpdateAudit(string actor)
    {
        AuditMetadata = AuditMetadata with { ModifiedAt = DateTime.UtcNow, ModifiedBy = actor };
    }
}

public record AuditMetadata(
    DateTime CreatedAt,
    string CreatedBy,
    string? IpAddress = null,
    string? DeviceInfo = null,
    DateTime? ModifiedAt = null,
    string? ModifiedBy = null);

public record ConsentInfo(int TermsVersion, int PrivacyPolicyVersion, bool MarketingOptIn, DateTime ConsentDate);
