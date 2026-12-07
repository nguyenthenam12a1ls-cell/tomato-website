using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Tomato.Application.Interfaces.ExternalServices;

namespace Tomato.Infrastructure.APIClients.Email;

public sealed class SmtpEmailClient : IEmailClient
{
    private readonly string? _smtpHost;
    private readonly int _smtpPort;
    private readonly string? _smtpUser;
    private readonly string? _smtpPass;
    private readonly string _frontendUrl;
    private readonly ILogger<SmtpEmailClient> _logger;

    public SmtpEmailClient(IConfiguration configuration, ILogger<SmtpEmailClient> logger)
    {
        _smtpHost = configuration["Email:Host"] ?? "smtp.gmail.com";
        _smtpPort = int.TryParse(configuration["Email:Port"], out var p) && p > 0 ? p : 587;
        _smtpUser = configuration["Email:User"] ?? configuration["EMAIL_USER"];
        _smtpPass = configuration["Email:Pass"] ?? configuration["EMAIL_PASS"];
        _frontendUrl = (configuration["FRONTEND_URL"] ?? "http://localhost:5173").TrimEnd('/');
        _logger = logger;
    }

    public async Task SendPasswordResetEmailAsync(string toEmail, string resetLink, CancellationToken ct = default)
    {
        var html = $@"
            <div style=""font-family: Arial, sans-serif; line-height: 1.6;"">
                <h2>Bạn đã yêu cầu đặt lại mật khẩu?</h2>
                <p>Vui lòng nhấp vào nút bên dưới để đặt lại mật khẩu của bạn. Link này sẽ hết hạn sau 15 phút.</p>
                <a href=""{resetLink}"" style=""background-color: tomato; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px; display: inline-block;"">
                    Đặt lại mật khẩu
                </a>
                <p>Nếu bạn không yêu cầu, vui lòng bỏ qua email này.</p>
            </div>";

        await TrySendAsync(toEmail, "Yêu cầu đặt lại mật khẩu của bạn", html, ct);
    }

    public async Task SendOrderConfirmationEmailAsync(
        string toEmail,
        int orderId,
        double amount,
        string currency,
        string paymentMethod,
        CancellationToken ct = default)
    {
        var html = $@"
            <div style=""font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; max-width: 600px; margin: auto; border: 1px solid #eeeeee; border-radius: 10px; overflow: hidden;"">
                <div style=""background-color: #ff6347; padding: 20px; text-align: center;"">
                    <h1 style=""color: white; margin: 0; font-size: 28px;"">Tomato Food</h1>
                </div>
                <div style=""padding: 30px; color: #333333;"">
                    <h2 style=""color: #ff6347;"">Cảm ơn bạn đã đặt hàng!</h2>
                    <p>Đơn hàng của bạn đã được xác nhận và đang trong quá trình chuẩn bị.</p>
                    <div style=""background-color: #f9f9f9; padding: 20px; border-radius: 8px; margin: 20px 0;"">
                        <p style=""margin: 5px 0;""><b>Mã đơn hàng:</b> #{orderId}</p>
                        <p style=""margin: 5px 0;""><b>Tổng thanh toán:</b> <span style=""color: #ff6347; font-weight: bold;"">{amount} {currency.ToUpperInvariant()}</span></p>
                        <p style=""margin: 5px 0;""><b>Phương thức:</b> {paymentMethod.ToUpperInvariant()}</p>
                        <p style=""margin: 5px 0;""><b>Trạng thái:</b> Đã thanh toán</p>
                    </div>
                    <a href=""{_frontendUrl}/myorders"" style=""display: inline-block; background-color: #ff6347; color: white; padding: 12px 25px; text-decoration: none; border-radius: 5px; font-weight: bold;"">Xem đơn hàng của tôi</a>
                </div>
            </div>";

        await TrySendAsync(toEmail, $"Xác nhận đơn hàng #{orderId}", html, ct);
    }

    private async Task TrySendAsync(string toEmail, string subject, string htmlBody, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_smtpUser) || string.IsNullOrWhiteSpace(_smtpPass) || string.IsNullOrWhiteSpace(_smtpHost))
        {
            _logger.LogInformation("Email SMTP credentials not configured; skipped sending '{Subject}' to {Recipient}", subject, toEmail);
            return;
        }

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(_smtpUser, "Tomato Food"),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(toEmail);

            using var client = new SmtpClient(_smtpHost, _smtpPort)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(_smtpUser, _smtpPass)
            };

            await client.SendMailAsync(message, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email '{Subject}' to {Recipient}", subject, toEmail);
        }
    }
}
