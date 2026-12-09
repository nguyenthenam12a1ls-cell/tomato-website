using FluentAssertions;
using Moq;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Services.Implementations;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Entities;

namespace Tomato.Tests.Unit;

public sealed class AiAssistantTests
{
    [Fact]
    public async Task RecommendationService_ShouldFilterAllergensSpiceDislikedAndScoreTopCategory()
    {
        var repo = new Mock<IRecommendationRepository>();

        repo.Setup(r => r.FindUserOrderHistoryWithFoodAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OrderItem>
            {
                new() { Food = new Food { Category = "Noodles" } }
            });
        var userTastePreference = new UserTastePreference
            {
                UserId = 10,
                SpicyTolerance = 1,
                IsVegetarian = false,
                Allergens = "[\"peanut\"]",
                DislikedIngredients = "[\"cilantro\"]",
                PreferredDiets = "[\"high-protein\"]"
            };

        repo.Setup(r => r.FindUserTastePreferenceAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userTastePreference);

        repo.Setup(r => r.FindAvailableFoodsPoolAsync(40, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Food>
            {
                new() { Id = 1, Name = "Spicy Ramen", Category = "Noodles", SpicyLevel = 3, Allergens = "[]", DietaryTags = "[]" },
                new() { Id = 2, Name = "Peanut Salad", Category = "Salad", SpicyLevel = 0, Allergens = "[\"peanut\"]", DietaryTags = "[]" },
                new() { Id = 3, Name = "Fresh Cilantro Bowl", Description = "Has fresh cilantro", Category = "Salad", SpicyLevel = 0, Allergens = "[]", DietaryTags = "[]" },
                new() { Id = 4, Name = "Beef Pho", Category = "Noodles", SpicyLevel = 1, Allergens = "[]", DietaryTags = "[\"high-protein\"]", StockQuantity = 10 },
                new() { Id = 5, Name = "Grilled Chicken", Category = "Salad", SpicyLevel = 0, Allergens = "[]", DietaryTags = "[]", StockQuantity = 10 }
            });

        var svc = new RecommendationService(repo.Object);
        var recs = await svc.GetRecommendationsForUserAsync(10);

        recs.Select(f => f.Id).Should().Equal(4, 5);
    }

    [Fact]
    public async Task ChatService_ShouldPreferAiThenCmsFaqThenDeterministicAssistantFallback()
    {
        var settings = new Mock<ISettingService>();
        var runtimeSettingPublicDto = new RuntimeSettingPublicDto(2.0, 0.08, false, "1900 866 286", "Tomato Food Delivery");
        settings.Setup(s => s.GetRuntimeConfigAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(runtimeSettingPublicDto);

        var cms = new Mock<ICmsService>();
        cms.Setup(c => c.GetPublicFaqsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<FaqItemDto>
            {
                new(1, "Giờ mở cửa?", "Từ 08:00 - 22:00 hàng ngày", "Chung", 1, "published", null, DateTime.UtcNow, DateTime.UtcNow)
            });

        var ai = new Mock<IAiChatClient>();
        ai.Setup(a => a.AskAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("Gemini live answer");

        var svc = new ChatService(settings.Object, cms.Object, ai.Object);
        var aiRes = await svc.AskQuestionAsync("Món gì ngon?");
        aiRes.Source.Should().Be("ai");
        aiRes.Reply.Should().Be("Gemini live answer");

        ai.Setup(a => a.AskAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Rate limit"));

        var faqRes = await svc.AskQuestionAsync("Giờ mở cửa?");
        faqRes.Source.Should().Be("cms_faq");
        faqRes.Reply.Should().Contain("08:00 - 22:00");

        var fallbackRes = await svc.AskQuestionAsync("Phí ship bao nhiêu?");
        fallbackRes.Source.Should().Be("assistant");
        fallbackRes.Reply.Should().Contain("$2.00");
    }
}
