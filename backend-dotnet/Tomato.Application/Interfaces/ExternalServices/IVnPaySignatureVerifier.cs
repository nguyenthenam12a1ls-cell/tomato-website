namespace Tomato.Application.Interfaces.ExternalServices;

public interface IVnPaySignatureVerifier
{
    bool VerifyReturnSignature(IReadOnlyDictionary<string, string> queryParams);
}
