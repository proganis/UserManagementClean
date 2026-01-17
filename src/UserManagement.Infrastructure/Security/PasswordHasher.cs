using UserManagement.Application.Common.Interfaces;
using BC = BCrypt.Net.BCrypt;

namespace UserManagement.Infrastructure.Security;

public class PasswordHasher : IPasswordHasher
{
    public string Hash(string password) => BC.HashPassword(password);

    public bool Verify(string password, string hash) => BC.Verify(password, hash);
}
