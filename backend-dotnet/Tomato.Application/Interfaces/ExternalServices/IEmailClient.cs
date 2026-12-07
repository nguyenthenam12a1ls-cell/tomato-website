namespace Tomato.Application.Interfaces.ExternalServices;

public interface IEmailClient
{
    Task SendPasswordResetEmailAsync(string toEmail, string resetLink, CancellationToken ct = default);
    Task SendOrderConfirmationEmailAsync(string toEmail, int orderId, double amount, string currency, string paymentMethod, CancellationToken ct = default);
}
