namespace Tomato.Application.Interfaces.ExternalServices;

public interface IJwtTokenGenerator
{
    string GenerateToken(int userId, string role);
    string GeneratePasswordResetToken(int userId);
    int? ValidatePasswordResetToken(string token);
}
