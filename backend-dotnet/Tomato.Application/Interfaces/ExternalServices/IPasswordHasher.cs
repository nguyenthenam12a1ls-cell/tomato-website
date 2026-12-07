namespace Tomato.Application.Interfaces.ExternalServices;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}
