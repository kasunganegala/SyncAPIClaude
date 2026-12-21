using Microsoft.AspNetCore.Identity;
using IPasswordHasher = Cigas.AutoSync.Application.Abstractions.Services.IPasswordHasher;
using PasswordCheck = Cigas.AutoSync.Application.Abstractions.Services.PasswordCheck;

namespace Cigas.AutoSync.Infrastructure.Security;

/// <summary>PBKDF2 password hashing from ASP.NET Core Identity (V3 format, 100,000 iterations, SHA-512).</summary>
internal sealed class PasswordHasherService : IPasswordHasher
{
    private static readonly DashboardUser HashUser = new();
    private readonly PasswordHasher<DashboardUser> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(HashUser, password);

    public PasswordCheck Verify(string passwordHash, string password) =>
        _hasher.VerifyHashedPassword(HashUser, passwordHash, password) switch
        {
            PasswordVerificationResult.Success => PasswordCheck.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordCheck.SuccessRehashNeeded,
            _ => PasswordCheck.Failed
        };
}
