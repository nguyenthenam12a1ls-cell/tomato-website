using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;

namespace Tomato.Application.Services.Interfaces;

public interface ICmsService
{
    Task<CmsSeedResultDto> SeedDefaultsAsync(ActorContext actor, CancellationToken ct = default);
    Task<IReadOnlyList<CmsPageDto>> GetPublicPagesAsync(CancellationToken ct = default);
    Task<CmsPageDto> GetPublicPageBySlugAsync(string slug, CancellationToken ct = default);
    Task<IReadOnlyList<HomeSectionDto>> GetPublicSectionsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<FaqItemDto>> GetPublicFaqsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<CmsPageDto>> ListAdminPagesAsync(CancellationToken ct = default);
    Task<CmsPageDto> CreatePageAsync(UpsertCmsPageRequest request, ActorContext actor, CancellationToken ct = default);
    Task<CmsPageDto> UpdatePageAsync(int id, UpsertCmsPageRequest request, ActorContext actor, CancellationToken ct = default);
    Task DeletePageAsync(int id, ActorContext actor, CancellationToken ct = default);

    Task<IReadOnlyList<HomeSectionDto>> ListAdminSectionsAsync(CancellationToken ct = default);
    Task<HomeSectionDto> UpsertSectionAsync(string sectionKey, UpsertHomeSectionRequest request, ActorContext actor, CancellationToken ct = default);
    Task<IReadOnlyList<HomeSectionDto>> ReorderSectionsAsync(IReadOnlyList<ReorderSectionItemRequest> items, ActorContext actor, CancellationToken ct = default);

    Task<IReadOnlyList<FaqItemDto>> ListAdminFaqsAsync(CancellationToken ct = default);
    Task<FaqItemDto> CreateFaqAsync(UpsertFaqRequest request, ActorContext actor, CancellationToken ct = default);
    Task<FaqItemDto> UpdateFaqAsync(int id, UpsertFaqRequest request, ActorContext actor, CancellationToken ct = default);
    Task DeleteFaqAsync(int id, ActorContext actor, CancellationToken ct = default);
}
