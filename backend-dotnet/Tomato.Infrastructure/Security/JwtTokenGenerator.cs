using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Tomato.Application.Interfaces.ExternalServices;

namespace Tomato.Infrastructure.Security;

public sealed class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly string _secret;
    private readonly int _expiryDays;

    public JwtTokenGenerator(IConfiguration configuration)
    {
        _secret = configuration["Jwt:Secret"]
            ?? configuration["JWT_SECRET"]
            ?? throw new InvalidOperationException("JWT Secret is not configured.");
        _expiryDays = int.TryParse(configuration["Jwt:ExpiryDays"], out var days) && days > 0 ? days : 7;
    }

    public string GenerateToken(int userId, string role)
    {
        var keyBytes = Encoding.UTF8.GetBytes(_secret);
        var symmetricSecurityKey = new SymmetricSecurityKey(keyBytes);
        var credentials = new SigningCredentials(
            symmetricSecurityKey,
            SecurityAlgorithms.HmacSha256);

        // Node.js signs { id } with jsonwebtoken; keep "id" claim plus standard claims for compatibility.
        var claims = new List<Claim>
        {
            new("id", userId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Role, role),
            new("role", role),
        };

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddDays(_expiryDays),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GeneratePasswordResetToken(int userId)
    {
        var keyBytes = Encoding.UTF8.GetBytes(_secret);
        var symmetricSecurityKey = new SymmetricSecurityKey(keyBytes);
        var credentials = new SigningCredentials(
            symmetricSecurityKey,
            SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new("id", userId.ToString()),
            new("purpose", "password_reset")
        };

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public int? ValidatePasswordResetToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var handler = new JwtSecurityTokenHandler();
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        try
        {
            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(15)
            };
            var principal = handler.ValidateToken(token, tokenValidationParameters, out _);

            var purpose = principal.FindFirst("purpose")?.Value;
            if (!string.IsNullOrEmpty(purpose) && purpose != "password_reset")
            {
                return null;
            }

            var idClaim = principal.FindFirst("id")?.Value
                ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(idClaim, out var userId) ? userId : null;
        }
        catch
        {
            return null;
        }
    }
}
