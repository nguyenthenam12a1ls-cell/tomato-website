using Tomato.Application.DTOs.Responses;
using Tomato.Domain.Entities;

namespace Tomato.Application.Interfaces.Repositories;

public interface ICmsRepository
{
    Task<IReadOnlyList<CmsPage>> FindAllPagesAsync(CancellationToken ct = default);
    Task<CmsPage?> FindPageBySlugAsync(string slug, CancellationToken ct = default);
    Task<CmsPage?> FindPageByIdAsync(int id, CancellationToken ct = default);
    Task<CmsPage> CreatePageAsync(CmsPage page, CancellationToken ct = default);
    Task<CmsPage> UpdatePageAsync(CmsPage page, CancellationToken ct = default);
    Task DeletePageAsync(CmsPage page, CancellationToken ct = default);

    Task<IReadOnlyList<HomeSection>> FindAllSectionsAsync(CancellationToken ct = default);
    Task<HomeSection> UpsertSectionAsync(string sectionKey, string title, string subtitle, string configJson, bool isVisible, int orderIndex, CancellationToken ct = default);
    Task UpdateSectionOrdersAsync(IReadOnlyList<(int Id, int OrderIndex)> items, CancellationToken ct = default);

    Task<IReadOnlyList<FaqItem>> FindAllFaqsAsync(CancellationToken ct = default);
    Task<FaqItem?> FindFaqByIdAsync(int id, CancellationToken ct = default);
    Task<FaqItem> CreateFaqAsync(FaqItem faq, CancellationToken ct = default);
    Task<FaqItem> UpdateFaqAsync(FaqItem faq, CancellationToken ct = default);
    Task DeleteFaqAsync(FaqItem faq, CancellationToken ct = default);
}
