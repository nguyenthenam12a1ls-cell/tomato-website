namespace Tomato.Application.DTOs.Responses;

public sealed record TastePreferenceDto(
    int UserId,
    int SpicyTolerance,
    bool IsVegetarian,
    IReadOnlyList<string> DislikedIngredients,
    IReadOnlyList<string> Allergens,
    IReadOnlyList<string> PreferredDiets,
    int? Id = null,
    DateTime? CreatedAt = null,
    DateTime? UpdatedAt = null);
