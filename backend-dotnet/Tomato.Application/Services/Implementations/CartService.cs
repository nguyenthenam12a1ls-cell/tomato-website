using System.Text.Json;
using Tomato.Application.DTOs.Requests;
using Tomato.Application.DTOs.Responses;
using Tomato.Application.Interfaces.Repositories;
using Tomato.Application.Services.Interfaces;
using Tomato.Domain.Exceptions;

namespace Tomato.Application.Services.Implementations;

public sealed class CartService : ICartService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ICartRepository _cartRepository;
    private readonly IFoodRepository _foodRepository;

    public CartService(ICartRepository cartRepository, IFoodRepository foodRepository)
    {
        _cartRepository = cartRepository;
        _foodRepository = foodRepository;
    }

    public async Task AddToCartAsync(int userId, CartItemMutationRequest request, CancellationToken ct = default)
    {
        await EnsureUserAndFoodValidAsync(userId, request.ItemId, ct);
        var cart = await _cartRepository.GetOrCreateCartWithItemsAsync(userId, ct);

        var optionHash = string.IsNullOrWhiteSpace(request.OptionHash) ? "default" : request.OptionHash.Trim();
        var optionsJson = "{}";

        var food = await _foodRepository.FindByIdWithDetailsAsync(request.ItemId, ct);
        if (food is not null)
        {
            var now = DateTime.UtcNow;
            var activeSale = food.FlashSales.FirstOrDefault(fs => fs.IsActive && fs.EndsAt > now);
            var basePrice = activeSale?.SalePrice ?? food.Price;
            var resolved = FoodCustomizationCalculator.ResolveAndPrice(food, basePrice, request.Customization);
            optionHash = resolved.OptionHash;
            optionsJson = resolved.OptionsJson;
        }

        await _cartRepository.IncrementItemAsync(
            cart.Id,
            request.ItemId,
            optionHash,
            optionsJson,
            request.Quantity ?? 1,
            ct);
    }

    public async Task RemoveFromCartAsync(int userId, CartItemMutationRequest request, CancellationToken ct = default)
    {
        await EnsureUserAndFoodValidAsync(userId, request.ItemId, ct);
        var cart = await _cartRepository.GetOrCreateCartWithItemsAsync(userId, ct);
        await _cartRepository.DecrementItemAsync(cart.Id, request.ItemId, request.OptionHash, ct);
    }

    public async Task<CartResponse> GetCartAsync(int userId, CancellationToken ct = default)
    {
        if (userId <= 0)
        {
            throw new BusinessRuleException("ID không hợp lệ");
        }
        if (!await _cartRepository.UserExistsAsync(userId, ct))
        {
            throw new EntityNotFoundException("Không tìm thấy user");
        }

        var cart = await _cartRepository.GetOrCreateCartWithItemsAsync(userId, ct);
        var now = DateTime.UtcNow;

        var legacyMap = cart.Items
            .GroupBy(i => i.FoodId.ToString())
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        var detailedItems = cart.Items.Select(ci =>
        {
            var food = ci.Food;
            var activeSale = food?.FlashSales.FirstOrDefault(fs => fs.IsActive && fs.EndsAt > now);
            var basePrice = activeSale?.SalePrice ?? food?.Price ?? 0;

            var summary = string.Empty;
            var unitPrice = basePrice;

            if (food is not null && !string.IsNullOrWhiteSpace(ci.OptionsJson) && ci.OptionsJson != "{}")
            {
                try
                {
                    var selection = ParseStoredSelection(ci.OptionsJson);
                    var resolved = FoodCustomizationCalculator.ResolveAndPrice(food, basePrice, selection);
                    summary = resolved.OptionsSummary;
                    unitPrice = resolved.FinalUnitPrice;
                }
                catch
                {
                    unitPrice = basePrice;
                }
            }

            return new CartDetailedItemDto(
                ci.FoodId,
                ci.OptionHash,
                summary,
                ci.OptionsJson,
                ci.Quantity,
                unitPrice);
        }).ToList();

        return new CartResponse
        {
            Success = true,
            Message = "Thao tác giỏ hàng thành công",
            Data = legacyMap,
            CartData = legacyMap,
            Items = detailedItems
        };
    }

    private static FoodCustomizationSelectionRequest? ParseStoredSelection(string optionsJson)
    {
        using var doc = JsonDocument.Parse(optionsJson);
        var root = doc.RootElement;
        var sel = new FoodCustomizationSelectionRequest();

        if (root.TryGetProperty("size", out var sizeEl) && sizeEl.TryGetProperty("code", out var codeEl))
        {
            sel.SizeCode = codeEl.GetString();
        }
        if (root.TryGetProperty("toppings", out var topEl) && topEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var t in topEl.EnumerateArray())
            {
                if (t.TryGetProperty("code", out var tc) && !string.IsNullOrWhiteSpace(tc.GetString()))
                {
                    sel.ToppingCodes.Add(tc.GetString()!);
                }
            }
        }
        if (root.TryGetProperty("preferences", out var prefEl) && prefEl.ValueKind == JsonValueKind.Object)
        {
            if (prefEl.TryGetProperty("spiceLevel", out var sp))
            {
                sel.SpiceLevel = sp.GetString();
            }
            if (prefEl.TryGetProperty("sugarLevel", out var su))
            {
                sel.SugarLevel = su.GetString();
            }
            if (prefEl.TryGetProperty("iceLevel", out var ic))
            {
                sel.IceLevel = ic.GetString();
            }
            if (prefEl.TryGetProperty("excludedIngredients", out var ex) && ex.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in ex.EnumerateArray())
                {
                    if (!string.IsNullOrWhiteSpace(item.GetString()))
                    {
                        sel.ExcludedIngredients.Add(item.GetString()!);
                    }
                }
            }
        }

        return sel;
    }

    private async Task EnsureUserAndFoodValidAsync(int userId, int foodId, CancellationToken ct)
    {
        if (userId <= 0)
        {
            throw new BusinessRuleException("ID không hợp lệ");
        }
        if (!await _cartRepository.UserExistsAsync(userId, ct))
        {
            throw new EntityNotFoundException("Không tìm thấy user");
        }
        if (foodId <= 0)
        {
            throw new BusinessRuleException("ID món ăn không hợp lệ");
        }
    }
}
