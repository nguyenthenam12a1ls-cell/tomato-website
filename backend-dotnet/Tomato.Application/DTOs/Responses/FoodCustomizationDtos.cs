namespace Tomato.Application.DTOs.Responses;

public sealed record FoodSizeOptionDto(
    string Code,
    string Label,
    double PriceDelta);

public sealed record FoodToppingOptionDto(
    string Code,
    string Label,
    double Price);

public sealed record FoodPreferenceSchemaDto(
    bool AllowSpice,
    IReadOnlyList<string> SpiceLevels,
    bool AllowSugarIce,
    IReadOnlyList<string> SugarLevels,
    IReadOnlyList<string> IceLevels,
    IReadOnlyList<string> ExcludableIngredients);

public sealed record FoodCustomizationConfigDto(
    IReadOnlyList<FoodSizeOptionDto> Sizes,
    IReadOnlyList<FoodToppingOptionDto> Toppings,
    FoodPreferenceSchemaDto Preferences);

public sealed record ResolvedFoodCustomizationDto(
    string OptionHash,
    string SizeCode,
    string SizeLabel,
    double SizePriceDelta,
    IReadOnlyList<FoodToppingOptionDto> Toppings,
    double ToppingsTotal,
    string? SpiceLevel,
    string? SugarLevel,
    string? IceLevel,
    IReadOnlyList<string> ExcludedIngredients,
    double BasePrice,
    double FinalUnitPrice,
    string OptionsSummary,
    string OptionsJson);
