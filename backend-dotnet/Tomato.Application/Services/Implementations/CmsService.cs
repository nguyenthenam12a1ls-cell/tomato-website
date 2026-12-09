using System.Text.Json;
using System.Text.RegularExpressions;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Mappings;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed partial class CmsService : ICmsService
{
    private static readonly CmsPage[] DefaultPages =
    [
        new()
        {
            Slug = "about-us",
            Title = "Về Chúng Tôi",
            Summary = "Câu chuyện thương hiệu, sứ mệnh và giá trị cốt lõi của Tomato Food Delivery.",
            Status = "published",
            Content = string.Join("\n\n",
                "Chào mừng bạn đến với Tomato! Chúng tôi không chỉ là một dịch vụ giao đồ ăn, chúng tôi là cầu nối mang đến những trải nghiệm ẩm thực chất lượng cao, tiện lợi và đáng tin cậy ngay tại ngưỡng cửa nhà bạn.",
                "## Sứ mệnh của chúng tôi",
                "Sứ mệnh của Tomato là \"Kết nối hương vị, trọn vẹn cuộc sống\". Chúng tôi hợp tác với những nhà hàng đối tác uy tín trên toàn quốc để đảm bảo từng phần ăn nóng hổi, chuẩn vị và minh bạch chi phí.",
                "## Giá trị cốt lõi",
                "- Chất lượng là ưu tiên số 1: Kiểm soát tiêu chuẩn vệ sinh an toàn thực phẩm chặt chẽ.\n- Khách hàng là trọng tâm: Hỗ trợ xuyên suốt từ đặt món đến theo dõi giao nhận.\n- Minh bạch chi phí: Giá món, thuế VAT và phí giao hàng hiển thị rõ ràng trước khi xác nhận."),
            SeoTitle = "Về Chúng Tôi | Tomato Food Delivery",
            SeoDescription = "Tìm hiểu sứ mệnh, tầm nhìn và giá trị cốt lõi của Tomato."
        },
        new()
        {
            Slug = "delivery",
            Title = "Chính sách Vận chuyển",
            Summary = "Phạm vi giao hàng, thời gian dự kiến và quy định hủy đơn.",
            Status = "published",
            Content = string.Join("\n\n",
                "Tại Tomato, một món ăn ngon chỉ trọn vẹn khi được giao đến tay bạn nhanh chóng và nguyên vẹn.",
                "## 1. Phạm vi & Thời gian giao hàng",
                "- Nội thành trung tâm: Giao nhanh trong 30-45 phút.\n- Khu vực lân cận: Giao hàng từ 45-75 phút tùy khoảng cách thực tế tới nhà hàng.",
                "## 2. Biểu phí giao hàng",
                "Phí giao hàng tiêu chuẩn được áp dụng minh bạch ngay tại Giỏ hàng và Thanh toán theo cấu hình hiện hành của hệ thống.",
                "## 3. Hủy đơn hàng",
                "Bạn có thể tự hủy đơn hàng trong mục Đơn hàng của tôi khi đơn vẫn đang ở trạng thái Đang chuẩn bị (Food Processing)."),
            SeoTitle = "Chính sách Vận chuyển | Tomato",
            SeoDescription = "Thông tin thời gian và chính sách giao hàng tại Tomato."
        },
        new()
        {
            Slug = "privacy-policy",
            Title = "Chính sách pháp lý & Bảo mật",
            Summary = "Cam kết thu thập, xử lý và bảo vệ thông tin cá nhân của khách hàng.",
            Status = "published",
            Content = string.Join("\n\n",
                "Bảo vệ dữ liệu cá nhân của bạn là ưu tiên hàng đầu của Tomato.",
                "## 1. Thông tin chúng tôi thu thập",
                "Chúng tôi chỉ thu thập thông tin cần thiết để xử lý đơn hàng gồm: họ tên, email, số điện thoại, địa chỉ giao hàng và dữ liệu phiên đăng nhập an toàn.",
                "## 2. Mục đích sử dụng",
                "Xác nhận và giao đơn hàng, thông báo trạng thái qua email, cá nhân hóa gợi ý món ăn theo hồ sơ khẩu vị bạn đã chọn và nâng cao chất lượng dịch vụ.",
                "## 3. Bảo mật & Chia sẻ thông tin",
                "Tomato cam kết không bán hoặc cho thuê thông tin cá nhân cho bên thứ ba vì mục đích thương mại. Dữ liệu thanh toán thẻ được xử lý trực tiếp qua cổng đạt chuẩn bảo mật (Stripe / VNPay)."),
            SeoTitle = "Chính sách Bảo mật | Tomato",
            SeoDescription = "Quyền riêng tư và bảo mật thông tin người dùng Tomato."
        },
        new()
        {
            Slug = "contact",
            Title = "Liên hệ & Hỗ trợ",
            Summary = "Kênh hỗ trợ khách hàng và hợp tác nhà hàng đối tác Tomato.",
            Status = "published",
            Content = string.Join("\n\n",
                "Đội ngũ chăm sóc khách hàng Tomato luôn sẵn sàng lắng nghe mọi góp ý, hỗ trợ đơn hàng và tư vấn hợp tác mở gian hàng.",
                "## Kênh hỗ trợ trực tiếp",
                "- Hotline hỗ trợ: Xem số hotline cập nhật ở chân trang hoặc trong mục Cài đặt hệ thống.\n- Email liên hệ: contact@tomato.vn\n- Thời gian làm việc: 08:00 - 22:00 tất cả các ngày trong tuần.",
                "## Gửi yêu cầu trực tuyến",
                "Bạn có thể gửi câu hỏi, góp ý hoặc báo cáo sự cố đơn hàng bằng biểu mẫu liên hệ ngay bên dưới."),
            SeoTitle = "Liên hệ | Tomato Food Delivery",
            SeoDescription = "Liên hệ đội ngũ hỗ trợ và hợp tác đối tác Tomato."
        }
    ];

    private static readonly HomeSection[] DefaultSections =
    [
        new()
        {
            SectionKey = "hero",
            Title = "Đồ ăn ngon, giao tận nơi",
            Subtitle = "Hàng trăm nhà hàng · Giao trong 30 phút · Tươi ngon đảm bảo",
            ConfigJson = JsonSerializer.Serialize(new
            {
                ctaText = "Khám phá",
                badges = new[] { "⚡ Giao nhanh 30'", "⭐ 4.8/5", "🛡️ Đảm bảo chất lượng" }
            }),
            IsVisible = true,
            OrderIndex = 1
        },
        new() { SectionKey = "explore_menu", Title = "Khám phá thực đơn", Subtitle = "Thỏa mãn vị giác của bạn với các danh mục ẩm thực phong phú của chúng tôi.", ConfigJson = "{}", IsVisible = true, OrderIndex = 2 },
        new() { SectionKey = "flash_sale", Title = "Flash Sale Hôm Nay", Subtitle = "Ưu đãi giới hạn trong khung giờ vàng", ConfigJson = "{}", IsVisible = true, OrderIndex = 3 },
        new() { SectionKey = "featured_restaurants", Title = "Nhà hàng nổi bật", Subtitle = "Khám phá các đối tác uy tín đang phục vụ", ConfigJson = "{}", IsVisible = true, OrderIndex = 4 },
        new() { SectionKey = "food_display", Title = "Món ngon gần bạn", Subtitle = "", ConfigJson = "{}", IsVisible = true, OrderIndex = 5 },
        new() { SectionKey = "promo_banners", Title = "Khuyến mãi & Ưu đãi", Subtitle = "", ConfigJson = "{}", IsVisible = true, OrderIndex = 6 },
        new() { SectionKey = "recommendations", Title = "Dựa trên lịch sử & khẩu vị của bạn", Subtitle = "", ConfigJson = "{}", IsVisible = true, OrderIndex = 7 },
        new() { SectionKey = "app_download", Title = "Tải ứng dụng Tomato", Subtitle = "Đặt món nhanh hơn trên iOS và Android", ConfigJson = "{}", IsVisible = true, OrderIndex = 8 },
        new()
        {
            SectionKey = "footer",
            Title = "Tomato",
            Subtitle = "Dịch vụ giao đồ ăn hàng đầu Việt Nam, kết nối hàng ngàn tinh hoa ẩm thực đến tận cửa nhà bạn.",
            ConfigJson = JsonSerializer.Serialize(new
            {
                phone = "+84-1900-866-286",
                email = "contact@tomato.vn",
                copyright = "© 2026 Tomato Food Delivery. All rights reserved.",
                facebookUrl = "https://facebook.com",
                twitterUrl = "https://twitter.com",
                linkedinUrl = "https://linkedin.com"
            }),
            IsVisible = true,
            OrderIndex = 9
        }
    ];

    private static readonly FaqItem[] DefaultFaqs =
    [
        new() { Question = "Phí giao hàng được tính như thế nào?", Answer = "Phí giao hàng tiêu chuẩn được tính theo cấu hình hệ thống hiện hành và hiển thị minh bạch ngay tại Giỏ hàng trước khi bạn thanh toán.", Category = "Giao hàng", OrderIndex = 1, Status = "published" },
        new() { Question = "Tomato hỗ trợ những hình thức thanh toán nào?", Answer = "Chúng tôi hỗ trợ thẻ quốc tế qua Stripe (USD), cổng thanh toán VNPay (VND) và tiền mặt khi nhận hàng COD (VND).", Category = "Thanh toán", OrderIndex = 2, Status = "published" },
        new() { Question = "Mất bao lâu để nhận được món ăn?", Answer = "Thời gian giao hàng trung bình từ 30-45 phút đối với các nhà hàng trong phạm vi nội thành kể từ khi đơn được xác nhận.", Category = "Giao hàng", OrderIndex = 3, Status = "published" },
        new() { Question = "Làm sao để áp dụng mã giảm giá (Voucher)?", Answer = "Bạn có thể chọn hoặc nhập mã khuyến mãi ngay trong trang Giỏ hàng trước khi chuyển sang bước Thanh toán.", Category = "Khuyến mãi", OrderIndex = 4, Status = "published" },
        new() { Question = "Tôi có thể hủy đơn hàng đã đặt không?", Answer = "Bạn có thể hủy đơn trực tiếp tại mục Đơn hàng của tôi khi trạng thái đơn hàng vẫn đang là Đang chuẩn bị (Food Processing).", Category = "Đơn hàng", OrderIndex = 5, Status = "published" },
        new() { Question = "Làm cách nào để lọc món theo dị ứng hoặc chế độ ăn?", Answer = "Hãy truy cập trang Cài đặt tài khoản sau khi đăng nhập để thiết lập mức độ ăn cay, chế độ ăn chay và danh sách thành phần dị ứng.", Category = "Tài khoản", OrderIndex = 6, Status = "published" }
    ];

    private readonly ICmsRepository _cmsRepository;
    private readonly IAuditLogRepository _auditLogRepository;

    public CmsService(ICmsRepository cmsRepository, IAuditLogRepository auditLogRepository)
    {
        _cmsRepository = cmsRepository;
        _auditLogRepository = auditLogRepository;
    }

    public async Task<CmsSeedResultDto> SeedDefaultsAsync(ActorContext actor, CancellationToken ct = default)
    {
        var existingPages = await _cmsRepository.FindAllPagesAsync(ct);
        var existingSections = await _cmsRepository.FindAllSectionsAsync(ct);
        var existingFaqs = await _cmsRepository.FindAllFaqsAsync(ct);

        var pageSlugs = existingPages.Select(p => p.Slug).ToHashSet();
        var sectionKeys = existingSections.Select(s => s.SectionKey).ToHashSet();
        var faqQuestions = existingFaqs.Select(f => f.Question.ToLowerInvariant()).ToHashSet();

        var createdCount = 0;
        var now = DateTime.UtcNow;

        foreach (var p in DefaultPages)
        {
            if (pageSlugs.Contains(p.Slug))
            {
                continue;
            }
            var cmsPage = new CmsPage
            {
                Slug = p.Slug,
                Title = p.Title,
                Summary = p.Summary,
                Content = p.Content,
                Status = p.Status,
                SeoTitle = p.SeoTitle,
                SeoDescription = p.SeoDescription,
                CreatedAt = now,
                UpdatedAt = now
            };
            await _cmsRepository.CreatePageAsync(cmsPage, ct);
            createdCount++;
        }

        foreach (var s in DefaultSections)
        {
            if (sectionKeys.Contains(s.SectionKey))
            {
                continue;
            }
            await _cmsRepository.UpsertSectionAsync(s.SectionKey, s.Title, s.Subtitle, s.ConfigJson, s.IsVisible, s.OrderIndex, ct);
            createdCount++;
        }

        foreach (var f in DefaultFaqs)
        {
            if (faqQuestions.Contains(f.Question.ToLowerInvariant()))
            {
                continue;
            }
            var faqItem = new FaqItem
            {
                Question = f.Question,
                Answer = f.Answer,
                Category = f.Category,
                OrderIndex = f.OrderIndex,
                Status = f.Status,
                CreatedAt = now,
                UpdatedAt = now
            };
            await _cmsRepository.CreateFaqAsync(faqItem, ct);
            createdCount++;
        }

        if (createdCount > 0 && actor.UserId.HasValue)
        {
            await _auditLogRepository.LogActionAsync(
                actor.UserId,
                actor.Role,
                "CMS_SEED_DEFAULTS",
                "CmsPage",
                "defaults",
                new { createdCount },
                ct);
        }

        return new CmsSeedResultDto(createdCount);
    }

    public async Task<IReadOnlyList<CmsPageDto>> GetPublicPagesAsync(CancellationToken ct = default)
    {
        var rows = await _cmsRepository.FindAllPagesAsync(ct);
        if (rows.Count == 0)
        {
            return DefaultPages.Select(p => p.ToDto()).ToList();
        }

        var now = DateTime.UtcNow;
        return rows.Where(p => IsPublishedNow(p.Status, p.PublishedAt, now)).Select(p => p.ToDto()).ToList();
    }

    public async Task<CmsPageDto> GetPublicPageBySlugAsync(string slug, CancellationToken ct = default)
    {
        var cleanSlug = slug.Trim();
        var page = await _cmsRepository.FindPageBySlugAsync(cleanSlug, ct);
        if (page is not null)
        {
            if (!IsPublishedNow(page.Status, page.PublishedAt, DateTime.UtcNow))
            {
                throw new EntityNotFoundException("Trang nội dung chưa được xuất bản hoặc không tồn tại");
            }
            return page.ToDto();
        }

        var fallback = DefaultPages.FirstOrDefault(p => p.Slug == cleanSlug)
            ?? throw new EntityNotFoundException("Không tìm thấy trang nội dung");
        return fallback.ToDto();
    }

    public async Task<IReadOnlyList<HomeSectionDto>> GetPublicSectionsAsync(CancellationToken ct = default)
    {
        var rows = await _cmsRepository.FindAllSectionsAsync(ct);
        var source = rows.Count > 0 ? rows : DefaultSections;
        return source
            .Where(s => s.IsVisible)
            .OrderBy(s => s.OrderIndex)
            .Select(s => s.ToDto())
            .ToList();
    }

    public async Task<IReadOnlyList<FaqItemDto>> GetPublicFaqsAsync(CancellationToken ct = default)
    {
        var rows = await _cmsRepository.FindAllFaqsAsync(ct);
        if (rows.Count == 0)
        {
            return DefaultFaqs.Select(f => f.ToDto()).ToList();
        }

        var now = DateTime.UtcNow;
        return rows
            .Where(f => IsPublishedNow(f.Status, f.PublishedAt, now))
            .OrderBy(f => f.OrderIndex)
            .Select(f => f.ToDto())
            .ToList();
    }

    public async Task<IReadOnlyList<CmsPageDto>> ListAdminPagesAsync(CancellationToken ct = default)
    {
        var rows = await _cmsRepository.FindAllPagesAsync(ct);
        return rows.Select(p => p.ToDto()).ToList();
    }

    public async Task<CmsPageDto> CreatePageAsync(UpsertCmsPageRequest request, ActorContext actor, CancellationToken ct = default)
    {
        var title = request.Title?.Trim() ?? string.Empty;
        var content = request.Content?.Trim() ?? string.Empty;
        var slug = ToSlug(string.IsNullOrWhiteSpace(request.Slug) ? title : request.Slug);
        if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(content) || string.IsNullOrEmpty(slug))
        {
            throw new BusinessRuleException("Tiêu đề, đường dẫn slug và nội dung là bắt buộc");
        }

        if (await _cmsRepository.FindPageBySlugAsync(slug, ct) is not null)
        {
            throw new ConflictException("Đường dẫn slug này đã tồn tại");
        }

        var now = DateTime.UtcNow;
        var cmsPage = new CmsPage
        {
            Slug = slug,
            Title = title,
            Summary = request.Summary?.Trim() ?? string.Empty,
            Content = content,
            Status = request.Status == "draft" ? "draft" : "published",
            PublishedAt = request.PublishedAt.ToUtc(),
            SeoTitle = request.SeoTitle?.Trim() ?? string.Empty,
            SeoDescription = request.SeoDescription?.Trim() ?? string.Empty,
            CreatedAt = now,
            UpdatedAt = now
        };
        var created = await _cmsRepository.CreatePageAsync(cmsPage, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "CMS_PAGE_CREATE",
            "CmsPage",
            created.Id.ToString(),
            new { created.Slug, created.Status },
            ct);

        return created.ToDto();
    }

    public async Task<CmsPageDto> UpdatePageAsync(int id, UpsertCmsPageRequest request, ActorContext actor, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("ID trang không hợp lệ");
        }
        var existing = await _cmsRepository.FindPageByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy trang nội dung");

        if (request.Title is not null)
        {
            existing.Title = request.Title.Trim();
        }
        if (request.Slug is not null)
        {
            existing.Slug = ToSlug(request.Slug);
        }
        if (request.Summary is not null)
        {
            existing.Summary = request.Summary.Trim();
        }
        if (request.Content is not null)
        {
            existing.Content = request.Content;
        }
        if (request.Status is not null)
        {
            existing.Status = request.Status == "draft" ? "draft" : "published";
        }
        if (request.PublishedAt.HasValue)
        {
            existing.PublishedAt = request.PublishedAt.ToUtc();
        }
        if (request.SeoTitle is not null)
        {
            existing.SeoTitle = request.SeoTitle.Trim();
        }
        if (request.SeoDescription is not null)
        {
            existing.SeoDescription = request.SeoDescription.Trim();
        }
        existing.UpdatedAt = DateTime.UtcNow;

        var updated = await _cmsRepository.UpdatePageAsync(existing, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "CMS_PAGE_UPDATE",
            "CmsPage",
            id.ToString(),
            new { updated.Slug, updated.Status },
            ct);

        return updated.ToDto();
    }

    public async Task DeletePageAsync(int id, ActorContext actor, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("ID trang không hợp lệ");
        }
        var existing = await _cmsRepository.FindPageByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy trang nội dung");

        await _cmsRepository.DeletePageAsync(existing, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "CMS_PAGE_DELETE",
            "CmsPage",
            id.ToString(),
            new { existing.Slug },
            ct);
    }

    public async Task<IReadOnlyList<HomeSectionDto>> ListAdminSectionsAsync(CancellationToken ct = default)
    {
        var rows = await _cmsRepository.FindAllSectionsAsync(ct);
        return rows.Select(s => s.ToDto()).ToList();
    }

    public async Task<HomeSectionDto> UpsertSectionAsync(string sectionKey, UpsertHomeSectionRequest request, ActorContext actor, CancellationToken ct = default)
    {
        var key = sectionKey.Trim();
        if (string.IsNullOrEmpty(key))
        {
            throw new BusinessRuleException("sectionKey là bắt buộc");
        }

        var configJson = request.Config.HasValue && request.Config.Value.ValueKind == JsonValueKind.Object
            ? request.Config.Value.GetRawText()
            : (!string.IsNullOrWhiteSpace(request.ConfigJson) ? request.ConfigJson! : "{}");

        var saved = await _cmsRepository.UpsertSectionAsync(
            key,
            request.Title?.Trim() ?? string.Empty,
            request.Subtitle?.Trim() ?? string.Empty,
            configJson,
            request.IsVisible ?? true,
            request.OrderIndex ?? 0,
            ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "CMS_SECTION_UPSERT",
            "HomeSection",
            saved.SectionKey,
            new { saved.IsVisible, saved.OrderIndex },
            ct);

        return saved.ToDto();
    }

    public async Task<IReadOnlyList<HomeSectionDto>> ReorderSectionsAsync(IReadOnlyList<ReorderSectionItemRequest> items, ActorContext actor, CancellationToken ct = default)
    {
        var pairs = items.Where(i => i.Id > 0).Select(i => (i.Id, i.OrderIndex)).ToList();
        await _cmsRepository.UpdateSectionOrdersAsync(pairs, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "CMS_SECTION_REORDER",
            "HomeSection",
            "all",
            items,
            ct);

        return await ListAdminSectionsAsync(ct);
    }

    public async Task<IReadOnlyList<FaqItemDto>> ListAdminFaqsAsync(CancellationToken ct = default)
    {
        var rows = await _cmsRepository.FindAllFaqsAsync(ct);
        return rows.Select(f => f.ToDto()).ToList();
    }

    public async Task<FaqItemDto> CreateFaqAsync(UpsertFaqRequest request, ActorContext actor, CancellationToken ct = default)
    {
        var q = request.Question?.Trim() ?? string.Empty;
        var a = request.Answer?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(q) || string.IsNullOrEmpty(a))
        {
            throw new BusinessRuleException("Câu hỏi và câu trả lời là bắt buộc");
        }

        var now = DateTime.UtcNow;
        var faqItem = new FaqItem
        {
            Question = q,
            Answer = a,
            Category = string.IsNullOrWhiteSpace(request.Category) ? "Chung" : request.Category.Trim(),
            OrderIndex = request.OrderIndex ?? 0,
            Status = request.Status == "draft" ? "draft" : "published",
            PublishedAt = request.PublishedAt.ToUtc(),
            CreatedAt = now,
            UpdatedAt = now
        };
        var created = await _cmsRepository.CreateFaqAsync(faqItem, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "CMS_FAQ_CREATE",
            "FaqItem",
            created.Id.ToString(),
            new { created.Question, created.Status },
            ct);

        return created.ToDto();
    }

    public async Task<FaqItemDto> UpdateFaqAsync(int id, UpsertFaqRequest request, ActorContext actor, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("ID FAQ không hợp lệ");
        }
        var existing = await _cmsRepository.FindFaqByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy FAQ");

        if (request.Question is not null)
        {
            existing.Question = request.Question.Trim();
        }
        if (request.Answer is not null)
        {
            existing.Answer = request.Answer.Trim();
        }
        if (request.Category is not null)
        {
            existing.Category = request.Category.Trim();
        }
        if (request.OrderIndex.HasValue)
        {
            existing.OrderIndex = request.OrderIndex.Value;
        }
        if (request.Status is not null)
        {
            existing.Status = request.Status == "draft" ? "draft" : "published";
        }
        if (request.PublishedAt.HasValue)
        {
            existing.PublishedAt = request.PublishedAt.ToUtc();
        }
        existing.UpdatedAt = DateTime.UtcNow;

        var updated = await _cmsRepository.UpdateFaqAsync(existing, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "CMS_FAQ_UPDATE",
            "FaqItem",
            id.ToString(),
            new { updated.Question, updated.Status },
            ct);

        return updated.ToDto();
    }

    public async Task DeleteFaqAsync(int id, ActorContext actor, CancellationToken ct = default)
    {
        if (id <= 0)
        {
            throw new BusinessRuleException("ID FAQ không hợp lệ");
        }
        var existing = await _cmsRepository.FindFaqByIdAsync(id, ct)
            ?? throw new EntityNotFoundException("Không tìm thấy FAQ");

        await _cmsRepository.DeleteFaqAsync(existing, ct);

        await _auditLogRepository.LogActionAsync(
            actor.UserId,
            actor.Role,
            "CMS_FAQ_DELETE",
            "FaqItem",
            id.ToString(),
            new { existing.Question },
            ct);
    }

    private static bool IsPublishedNow(string? status, DateTime? publishedAt, DateTime utcNow)
    {
        return string.Equals(status, "published", StringComparison.Ordinal) &&
        (!publishedAt.HasValue || publishedAt.Value <= utcNow);
    }

    private static string ToSlug(string? text)
    {
        return SlugRegex().Replace((text ?? string.Empty).Trim().ToLowerInvariant(), "-").Trim('-');
    }

    [GeneratedRegex("[^a-z0-9-]+")]
    private static partial Regex SlugRegex();
}
