namespace Tomato.Application.DTOs.Requests;

public sealed class CartItemMutationRequest
{
    public int ItemId { get; set; }
    public string? OptionHash { get; set; }
    public int? Quantity { get; set; }
    public FoodCustomizationSelectionRequest? Customization { get; set; }
}
