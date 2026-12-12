using HW9.Models;
using Microsoft.AspNetCore.Identity;

namespace HW9.Security;

public sealed class DemoUserStore
{
    private readonly PasswordHasher<DemoUser> _passwordHasher = new();
    private readonly Dictionary<string, DemoUser> _users;

    public DemoUserStore()
    {
        _users = new Dictionary<string, DemoUser>(StringComparer.OrdinalIgnoreCase);
        AddUser("alice", ["user", "admin"], "p@ss");
        AddUser("bob", ["user"], "p@ss");
    }

    public DemoUser? Validate(string? username, string? password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            return null;

        if (!_users.TryGetValue(username.Trim(), out var user))
            return null;

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result == PasswordVerificationResult.Failed ? null : user;
    }

    public DemoUser? Find(string? username) =>
        !string.IsNullOrWhiteSpace(username) &&
        _users.TryGetValue(username.Trim(), out var user)
            ? user
            : null;

    private void AddUser(string username, string[] roles, string password)
    {
        var uninitialized = new DemoUser(username, roles, "");
        var user = uninitialized with
        {
            PasswordHash = _passwordHasher.HashPassword(uninitialized, password)
        };
        _users.Add(username, user);
    }
}
