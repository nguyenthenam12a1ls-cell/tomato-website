using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Domain.Entities;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public static class FoodCustomizationCalculator
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly FoodSizeOptionDto[] DefaultSizes =
    [
        new("S", "Size S (Nhỏ)", 0.0),
        new("M", "Size M (Tiêu chuẩn)", 2.0),
        new("L", "Size L (Lớn)", 4.0)
    ];

    private static readonly FoodToppingOptionDto[] SavoryToppings =
    [
        new("cheese", "Phô mai Mozzarella", 1.5),
        new("egg", "Trứng lòng đào / ốp la", 1.0),
        new("sausage", "Xúc xích nướng", 2.0),
        new("extra_meat", "Thêm thịt đặc biệt", 3.0),
        new("mushroom", "Nấm xào bơ tỏi", 1.5),
        new("avocado", "Bơ tươi lát", 1.5)
    ];

    private static readonly FoodToppingOptionDto[] VegetarianToppings =
    [
        new("cheese", "Phô mai Mozzarella", 1.5),
        new("mushroom", "Nấm xào thảo mộc", 1.5),
        new("avocado", "Bơ tươi lát", 1.5),
        new("tofu", "Đậu hũ non chiên giòn", 1.0)
    ];

    private static readonly FoodToppingOptionDto[] DessertToppings =
    [
        new("cream", "Kem tươi Vanilla", 1.0),
        new("cheese_foam", "Kem phô mai mặn", 1.5),
        new("boba", "Trân châu đường đen", 1.0),
        new("almonds", "Hạnh nhân nướng", 1.0)
    ];

    private static readonly string[] DefaultSpiceLevels = ["Không cay", "Ít cay", "Cay vừa", "Siêu cay"];
    private static readonly string[] DefaultSugarLevels = ["0%", "30%", "50%", "70%", "100%"];
    private static readonly string[] DefaultIceLevels = ["Không đá", "Ít đá", "Bình thường"];
    private static readonly string[] SavoryExcludables = ["Hành lá", "Ngò rí", "Tỏi", "Tiêu", "Đậu phộng"];
    private static readonly string[] DessertExcludables = ["Sốt kem", "Đậu phộng", "Quế"];

    public static FoodCustomizationConfigDto GetConfigForFood(Food food)
    {
        if (!string.IsNullOrWhiteSpace(food.CustomizationConfigJson))
        {
            try
            {
                var custom = JsonSerializer.Deserialize<FoodCustomizationConfigDto>(food.CustomizationConfigJson, JsonOptions);
                if (custom is not null && custom.Sizes.Count > 0)
                {
                    return custom;
                }
            }
            catch
            {
                // Fall back to deterministic category config
            }
        }

        var cat = food.Category ?? string.Empty;
        var isSweet = cat.Contains("Tráng miệng", StringComparison.OrdinalIgnoreCase) ||
                      cat.Contains("Dessert", StringComparison.OrdinalIgnoreCase) ||
                      cat.Contains("Đồ uống", StringComparison.OrdinalIgnoreCase);

        var toppings = isSweet
            ? DessertToppings
            : food.IsVegetarian
                ? VegetarianToppings
                : SavoryToppings;

        var prefs = new FoodPreferenceSchemaDto(
            AllowSpice: !isSweet,
            SpiceLevels: isSweet ? [] : DefaultSpiceLevels,
            AllowSugarIce: isSweet,
            SugarLevels: isSweet ? DefaultSugarLevels : [],
            IceLevels: isSweet ? DefaultIceLevels : [],
            ExcludableIngredients: isSweet ? DessertExcludables : SavoryExcludables);

        return new FoodCustomizationConfigDto(DefaultSizes, toppings, prefs);
    }

    public static ResolvedFoodCustomizationDto ResolveAndPrice(Food food, double baseEffectivePrice, FoodCustomizationSelectionRequest? selection)
    {
        var config = GetConfigForFood(food);
        var requestedSizeCode = string.IsNullOrWhiteSpace(selection?.SizeCode)
            ? config.Sizes[0].Code
            : selection.SizeCode.Trim().ToUpperInvariant();

        var size = config.Sizes.FirstOrDefault(s => string.Equals(s.Code, requestedSizeCode, StringComparison.OrdinalIgnoreCase))
            ?? throw new BusinessRuleException($"Kích cỡ '{requestedSizeCode}' không hợp lệ cho món {food.Name}");

        var toppingMap = config.Toppings.ToDictionary(t => t.Code, StringComparer.OrdinalIgnoreCase);
        var resolvedToppings = new List<FoodToppingOptionDto>();
        if (selection?.ToppingCodes is { Count: > 0 })
        {
            foreach (var rawCode in selection.ToppingCodes
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!toppingMap.TryGetValue(rawCode, out var matchedTopping))
                {
                    throw new BusinessRuleException($"Topping '{rawCode}' không hợp lệ cho món {food.Name}");
                }
                resolvedToppings.Add(matchedTopping);
            }
        }

        var spice = CleanPreference(selection?.SpiceLevel);
        if (spice is not null && config.Preferences.SpiceLevels.Count > 0 &&
            !config.Preferences.SpiceLevels.Contains(spice, StringComparer.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException($"Mức độ cay '{spice}' không hợp lệ");
        }

        var sugar = CleanPreference(selection?.SugarLevel);
        if (sugar is not null && config.Preferences.SugarLevels.Count > 0 &&
            !config.Preferences.SugarLevels.Contains(sugar, StringComparer.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException($"Mức đường '{sugar}' không hợp lệ");
        }

        var ice = CleanPreference(selection?.IceLevel);
        if (ice is not null && config.Preferences.IceLevels.Count > 0 &&
            !config.Preferences.IceLevels.Contains(ice, StringComparer.OrdinalIgnoreCase))
        {
            throw new BusinessRuleException($"Lượng đá '{ice}' không hợp lệ");
        }

        var excluded = (selection?.ExcludedIngredients ?? [])
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Where(x => x.Length <= 40)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(8)
            .ToList();

        var toppingsTotal = Math.Round(resolvedToppings.Sum(t => t.Price), 2, MidpointRounding.AwayFromZero);
        var finalUnitPrice = Math.Round(
            Math.Max(0, baseEffectivePrice + size.PriceDelta + toppingsTotal),
            2,
            MidpointRounding.AwayFromZero);

        var isDefault = string.Equals(size.Code, config.Sizes[0].Code, StringComparison.OrdinalIgnoreCase)
            && resolvedToppings.Count == 0
            && spice is null
            && sugar is null
            && ice is null
            && excluded.Count == 0;

        var summaryParts = new List<string>();
        if (!string.Equals(size.Code, config.Sizes[0].Code, StringComparison.OrdinalIgnoreCase) || resolvedToppings.Count > 0)
        {
            summaryParts.Add(size.PriceDelta > 0 ? $"{size.Label} (+${size.PriceDelta:0.##})" : size.Label);
        }
        if (resolvedToppings.Count > 0)
        {
            summaryParts.Add("Topping: " + string.Join(", ", resolvedToppings.Select(t => t.Label)));
        }
        if (spice is not null)
        {
            summaryParts.Add(spice);
        }
        if (sugar is not null)
        {
            summaryParts.Add($"Đường {sugar}");
        }
        if (ice is not null)
        {
            summaryParts.Add(ice);
        }
        if (excluded.Count > 0)
        {
            summaryParts.Add("Không: " + string.Join(", ", excluded));
        }

        var optionsSummary = string.Join(" · ", summaryParts);

        var snapshotPayload = new
        {
            size = new { size.Code, size.Label, size.PriceDelta },
            toppings = resolvedToppings.Select(t => new { t.Code, t.Label, t.Price }),
            preferences = new { spiceLevel = spice, sugarLevel = sugar, iceLevel = ice, excludedIngredients = excluded },
            basePrice = Math.Round(baseEffectivePrice, 2, MidpointRounding.AwayFromZero),
            toppingsTotal,
            finalUnitPrice
        };
        var optionsJson = JsonSerializer.Serialize(snapshotPayload, JsonOptions);
        var optionHash = isDefault
            ? "default"
            : ComputeShortHash(
                $"{size.Code}|{string.Join(",", resolvedToppings.Select(t => t.Code).OrderBy(c => c))}|{spice}|{sugar}|{ice}|{string.Join(",", excluded.OrderBy(e => e))}");

        return new ResolvedFoodCustomizationDto(
            optionHash,
            size.Code,
            size.Label,
            size.PriceDelta,
            resolvedToppings,
            toppingsTotal,
            spice,
            sugar,
            ice,
            excluded,
            Math.Round(baseEffectivePrice, 2, MidpointRounding.AwayFromZero),
            finalUnitPrice,
            optionsSummary,
            optionsJson);
    }

    private static string? CleanPreference(string? val)
    {
        return string.IsNullOrWhiteSpace(val) ? null : val.Trim();
    }

    private static string ComputeShortHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes)[..12].ToLowerInvariant();
    }
}
