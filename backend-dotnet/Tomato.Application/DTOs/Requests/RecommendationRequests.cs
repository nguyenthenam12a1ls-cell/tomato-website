using System.Text.Json;

namespace Tomato.Application.DTOs.Requests;

public sealed class UpdateTastePreferenceRequest
{
    public int? SpicyTolerance { get; set; }
    public bool? IsVegetarian { get; set; }
    public JsonElement? DislikedIngredients { get; set; }
    public JsonElement? Allergens { get; set; }
    public JsonElement? PreferredDiets { get; set; }
}
