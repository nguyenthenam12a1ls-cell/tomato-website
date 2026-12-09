using System.Text.Json;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Mappings;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed class RecommendationService : IRecommendationService
{
    private readonly IRecommendationRepository _recommendationRepository;

    public RecommendationService(IRecommendationRepository recommendationRepository)
    {
        _recommendationRepository = recommendationRepository;
    }

    public async Task<TastePreferenceDto> GetTastePreferenceAsync(int userId, CancellationToken ct = default)
    {
        if (userId <= 0)
        {
            throw new UnauthorizedDomainException("Không xác định được người dùng");
        }
        var pref = await _recommendationRepository.FindUserTastePreferenceAsync(userId, ct);
        return SerializePreference(pref, userId);
    }

    public async Task<TastePreferenceDto> UpdateTastePreferenceAsync(int userId, UpdateTastePreferenceRequest request, CancellationToken ct = default)
    {
        if (userId <= 0)
        {
            throw new UnauthorizedDomainException("Không xác định được người dùng");
        }

        var spicyTolerance = Math.Clamp(request.SpicyTolerance ?? 1, 0, 3);
        var isVegetarian = request.IsVegetarian ?? false;

        var disliked = ParseFlexibleList(request.DislikedIngredients);
        var allergens = ParseFlexibleList(request.Allergens);
        var preferredDiets = ParseFlexibleList(request.PreferredDiets);

        var saved = await _recommendationRepository.UpsertUserTastePreferenceAsync(
            userId,
            spicyTolerance,
            isVegetarian,
            JsonArrayHelper.SerializeStringList(disliked),
            JsonArrayHelper.SerializeStringList(allergens),
            JsonArrayHelper.SerializeStringList(preferredDiets),
            ct);

        return SerializePreference(saved, userId);
    }

    public async Task<IReadOnlyList<FoodDto>> GetRecommendationsForUserAsync(int userId, CancellationToken ct = default)
    {
        if (userId <= 0)
        {
            throw new UnauthorizedDomainException("Không xác định được người dùng");
        }

        var history = await _recommendationRepository.FindUserOrderHistoryWithFoodAsync(userId, ct);
        var topCategory = history
            .Where(oi => oi.Food is not null && !string.IsNullOrWhiteSpace(oi.Food.Category))
            .GroupBy(oi => oi.Food!.Category)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .FirstOrDefault();

        var rawPref = await _recommendationRepository.FindUserTastePreferenceAsync(userId, ct);
        var now = DateTime.UtcNow;

        if (rawPref is null)
        {
            var fallbackFoods = await _recommendationRepository.FindFoodsByTopCategoryAsync(topCategory, 4, ct);
            return fallbackFoods.Select(f => f.ToFoodDto(now)).ToList();
        }

        var pref = SerializePreference(rawPref, userId);
        var pool = await _recommendationRepository.FindAvailableFoodsPoolAsync(40, ct);

        var userAllergens = pref.Allergens.Select(a => a.ToLowerInvariant()).ToHashSet();
        var dislikedTerms = pref.DislikedIngredients.Select(d => d.ToLowerInvariant()).Where(d => d.Length > 0).ToList();
        var preferredDiets = pref.PreferredDiets.Select(p => p.ToLowerInvariant()).ToList();

        var scored = new List<(Food Food, int Score)>();

        foreach (var food in pool)
        {
            if (pref.IsVegetarian && !food.IsVegetarian)
            {
                continue;
            }
            if (food.SpicyLevel > pref.SpicyTolerance)
            {
                continue;
            }

            var foodAllergens = JsonArrayHelper.ParseStringList(food.Allergens).Select(a => a.ToLowerInvariant());
            if (foodAllergens.Any(fa => userAllergens.Contains(fa)))
            {
                continue;
            }

            var text = $"{food.Name} {food.Description}".ToLowerInvariant();
            if (dislikedTerms.Any(term => text.Contains(term, StringComparison.Ordinal)))
            {
                continue;
            }

            var score = 0;
            if (!string.IsNullOrEmpty(topCategory) && string.Equals(food.Category, topCategory, StringComparison.Ordinal))
            {
                score += 3;
            }

            var foodDiets = JsonArrayHelper.ParseStringList(food.DietaryTags).Select(d => d.ToLowerInvariant()).ToHashSet();
            foreach (var diet in preferredDiets)
            {
                if (foodDiets.Contains(diet))
                {
                    score += 2;
                }
            }

            if (food.StockQuantity > 0)
            {
                score += 1;
            }

            scored.Add((food, score));
        }

        return scored
            .OrderByDescending(x => x.Score)
            .Take(4)
            .Select(x => x.Food.ToFoodDto(now))
            .ToList();
    }

    private static TastePreferenceDto SerializePreference(UserTastePreference? pref, int userId)
    {
        return pref is null
            ? new TastePreferenceDto(userId, 1, false, [], [], [])
            : new TastePreferenceDto(
                pref.UserId,
                pref.SpicyTolerance,
                pref.IsVegetarian,
                JsonArrayHelper.ParseStringList(pref.DislikedIngredients),
                JsonArrayHelper.ParseStringList(pref.Allergens),
                JsonArrayHelper.ParseStringList(pref.PreferredDiets),
                pref.Id,
                pref.CreatedAt,
                pref.UpdatedAt);
    }

    private static IReadOnlyList<string> ParseFlexibleList(JsonElement? element)
    {
        if (!element.HasValue)
        {
            return [];
        }
        var el = element.Value;
        return el.ValueKind switch
        {
            JsonValueKind.Array => el.EnumerateArray()
                .Select(x => x.ValueKind == JsonValueKind.String ? x.GetString() : x.GetRawText())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s!.Trim())
                .ToList(),
            JsonValueKind.String => JsonArrayHelper.ParseStringList(el.GetString()),
            _ => []
        };
    }
}
