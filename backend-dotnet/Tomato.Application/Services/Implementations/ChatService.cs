using System.Globalization;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed class ChatService : IChatService
{
    private readonly ISettingService _settingService;
    private readonly ICmsService _cmsService;
    private readonly IAiChatClient _aiChatClient;

    public ChatService(
        ISettingService settingService,
        ICmsService cmsService,
        IAiChatClient aiChatClient)
    {
        _settingService = settingService;
        _cmsService = cmsService;
        _aiChatClient = aiChatClient;
    }

    public async Task<ChatAskResponseDto> AskQuestionAsync(string? question, CancellationToken ct = default)
    {
        var trimmed = question?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new BusinessRuleException("Vui lòng nhập nội dung câu hỏi");
        }

        RuntimeSettingPublicDto config;
        try
        {
            config = await _settingService.GetRuntimeConfigAsync(ct);
        }
        catch
        {
            config = new RuntimeSettingPublicDto(2.0, 0.08, false, "1900 866 286", "Tomato Food Delivery");
        }

        var vatPercent = (int)Math.Round(config.VatRate * 100.0, MidpointRounding.AwayFromZero);
        var feeStr = config.DeliveryFeeUsd.ToString("0.00", CultureInfo.InvariantCulture);

        var prompt =
            $"Bạn là Tomato Assistant của nền tảng đặt món {config.PlatformName}. " +
            $"Trả lời ngắn gọn, thân thiện bằng tiếng Việt. Thông tin chính xác: Phí giao hàng ${feeStr}, " +
            $"VAT {vatPercent}%, hỗ trợ Stripe/VNPay/COD, hotline {config.SupportHotline}. " +
            $"Chỉ hủy được đơn khi trạng thái là Food Processing.\n\nCâu hỏi khách hàng: {trimmed}";

        try
        {
            var aiReply = await _aiChatClient.AskAsync(prompt, ct);
            if (!string.IsNullOrWhiteSpace(aiReply))
            {
                return new ChatAskResponseDto(aiReply.Trim(), "ai");
            }
        }
        catch
        {
            // Graceful fallback when Gemini is unavailable or rate-limited
        }

        try
        {
            var faqs = await _cmsService.GetPublicFaqsAsync(ct);
            var exactFaq = faqs.FirstOrDefault(f =>
                string.Equals(f.Question.Trim(), trimmed, StringComparison.OrdinalIgnoreCase));
            if (exactFaq is not null)
            {
                return new ChatAskResponseDto(exactFaq.Answer, "cms_faq");
            }
        }
        catch
        {
            // Ignore CMS lookup errors in fallback
        }

        return new ChatAskResponseDto(MatchRuleBasedAnswer(trimmed, config, feeStr, vatPercent), "assistant");
    }

    private static string MatchRuleBasedAnswer(
        string question,
        RuntimeSettingPublicDto ctx,
        string feeStr,
        int vatPercent)
    {
        var q = question.ToLowerInvariant();

        if (q.Contains("ship") || q.Contains("phí") || q.Contains("vận chuyển") || q.Contains("giao hàng"))
        {
            return $"Phí giao hàng tiêu chuẩn hiện tại trên {ctx.PlatformName} là ${feeStr} (thuế VAT {vatPercent}%). Thời gian giao trung bình trong nội thành là 30-45 phút tùy khoảng cách nhà hàng.";
        }
        if (q.Contains("giờ") || q.Contains("mở cửa") || q.Contains("hoạt động"))
        {
            return "Các đối tác nhà hàng trên Tomato thường phục vụ từ 08:00 đến 22:00 hằng ngày. Bạn có thể xem giờ mở cửa chính xác ngay trên thẻ của từng nhà hàng.";
        }
        if (q.Contains("thanh toán") || q.Contains("stripe") || q.Contains("vnpay") || q.Contains("cod"))
        {
            return "Tomato hỗ trợ 3 phương thức thanh toán an toàn: Thẻ quốc tế qua Stripe (USD), Cổng VNPay (VND) và Tiền mặt khi nhận hàng COD (VND).";
        }
        if (q.Contains("mã giảm giá") || q.Contains("voucher") || q.Contains("flash sale"))
        {
            return "Bạn có thể xem tất cả mã ưu đãi tại mục 'Ưu đãi' trên thanh điều hướng hoặc chọn trực tiếp mã giảm giá trong trang 'Giỏ hàng' trước khi bấm Thanh toán.";
        }
        if (q.Contains("hủy") || q.Contains("đổi trả"))
        {
            return "Bạn có thể hủy đơn tại mục 'Đơn hàng của tôi' (My Orders) khi đơn vẫn đang ở trạng thái 'Đang chuẩn bị' (Food Processing).";
        }
        if (q.Contains("theo dõi") || q.Contains("đơn hàng"))
        {
            return "Sau khi đặt hàng, hãy vào 'Đơn hàng của tôi' và nhấn 'Chi tiết' để xem tiến trình trực quan 3 bước cùng trạng thái thanh toán của đơn.";
        }
        if (q.Contains("mật khẩu") || q.Contains("tài khoản") || q.Contains("khẩu vị") || q.Contains("dị ứng"))
        {
            return $"Bạn có thể đổi mật khẩu hoặc thiết lập khẩu vị ăn uống/dị ứng trong trang 'Cài đặt tài khoản'. Nếu cần hỗ trợ khẩn cấp, hãy gọi hotline {ctx.SupportHotline}.";
        }

        return $"Chào bạn! Tôi là trợ lý {ctx.PlatformName}. Bạn có thể hỏi tôi về phí giao hàng (${feeStr}), cách dùng voucher, thanh toán Stripe/VNPay/COD, theo dõi/hủy đơn hoặc liên hệ hotline {ctx.SupportHotline}.";
    }
}
