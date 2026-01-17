namespace UserManagement.Application.Common.Interfaces;

public interface ICurrentUserContext
{
    Guid? UserId { get; }
    string? Username { get; }
    IEnumerable<string> Roles { get; }
    bool IsInRole(string role);
}
