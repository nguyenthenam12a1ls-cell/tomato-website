namespace Tomato.Application.Interfaces.ExternalServices;

public interface IStripeWebhookParser
{
    StripeWebhookEventData? ParseAndVerify(string rawBody, string? signatureHeader);
}
