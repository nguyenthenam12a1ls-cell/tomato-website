using Tomato.Domain.Constants;

namespace Tomato.Domain.Entities;

public class UserTastePreference
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int SpicyTolerance { get; set; } = 1;
    public bool IsVegetarian { get; set; }
    public string DislikedIngredients { get; set; } = "[]";
    public string Allergens { get; set; } = "[]";
    public string PreferredDiets { get; set; } = "[]";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User User { get; set; } = null!;
}
