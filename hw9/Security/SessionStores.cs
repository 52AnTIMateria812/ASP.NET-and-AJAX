using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace HW9.Security;

public sealed class CookieSessionStore
{
    private readonly ConcurrentDictionary<string, byte> _activeSessions = new();

    public void Add(string sessionId) => _activeSessions.TryAdd(sessionId, 0);

    public bool IsActive(string sessionId) => _activeSessions.ContainsKey(sessionId);

    public void Revoke(string sessionId) => _activeSessions.TryRemove(sessionId, out _);
}

public sealed class RefreshTokenStore
{
    private readonly ConcurrentDictionary<string, RefreshTokenEntry> _tokens = new();

    public void Save(string username, string token, DateTimeOffset expiresAt) =>
        _tokens[Hash(token)] = new RefreshTokenEntry(username, expiresAt);

    public bool TryConsume(string? token, out RefreshTokenEntry? entry)
    {
        entry = null;
        if (string.IsNullOrWhiteSpace(token) ||
            !_tokens.TryRemove(Hash(token), out var stored))
        {
            return false;
        }

        if (stored.ExpiresAt <= DateTimeOffset.UtcNow)
            return false;

        entry = stored;
        return true;
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

public sealed record RefreshTokenEntry(string Username, DateTimeOffset ExpiresAt);
