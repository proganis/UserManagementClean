namespace UserManagement.Application.Common.Interfaces;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface ITokenProvider
{
    string GenerateToken(Guid userId, string username, IEnumerable<string> roles);
}

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
