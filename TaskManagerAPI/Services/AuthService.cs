using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Services;

public class AuthService
{
    private readonly IConfiguration _config;
    private readonly PasswordHasher<User> _passwordHasher = new();

    public AuthService(IConfiguration config)
    {
        _config = config;
    }

    public string GenerateToken(User user)
    {
        var issuer = _config["Jwt:Issuer"] ?? "TaskManagerAPI";
        var audience = _config["Jwt:Audience"] ?? "TaskManagerUI";
        var keyText = _config["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is missing.");

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Email, user.Email)
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(keyText)
        );

        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            notBefore: DateTime.UtcNow,
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string HashPassword(User user, string password)
    {
        return _passwordHasher.HashPassword(user, password);
    }

    public bool VerifyPassword(User user, string password)
    {
        if (IsLegacyPlainTextPassword(user.Password))
        {
            return string.Equals(user.Password, password, StringComparison.Ordinal);
        }

        var result = _passwordHasher.VerifyHashedPassword(user, user.Password, password);
        return result == PasswordVerificationResult.Success
            || result == PasswordVerificationResult.SuccessRehashNeeded;
    }

    public void UpgradeLegacyPassword(User user, string password)
    {
        if (IsLegacyPlainTextPassword(user.Password))
        {
            user.Password = HashPassword(user, password);
        }
    }

    private static bool IsLegacyPlainTextPassword(string password)
    {
        return !string.IsNullOrWhiteSpace(password) && !password.StartsWith("AQAAAA", StringComparison.Ordinal);
    }
}
