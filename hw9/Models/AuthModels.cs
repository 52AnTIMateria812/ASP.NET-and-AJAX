namespace HW9.Models;

public sealed record DemoUser(string Username, IReadOnlyList<string> Roles, string PasswordHash);

public sealed record LoginForm(string? Username, string? Password, bool RememberMe);

public sealed record TokenRequest(string? Username, string? Password);

public sealed record RefreshRequest(string? RefreshToken);

public sealed record TokenResponse(
    string AccessToken,
    string RefreshToken,
    string TokenType,
    int ExpiresIn);

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = "";

    public string Issuer { get; set; } = "";

    public string Audience { get; set; } = "";
}
