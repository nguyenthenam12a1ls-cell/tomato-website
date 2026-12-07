namespace Tomato.Domain.Entities;

public class HomeSection
{
    public int Id { get; set; }
    public string SectionKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string ConfigJson { get; set; } = "{}";
    public bool IsVisible { get; set; } = true;
    public int OrderIndex { get; set; }
    public DateTime UpdatedAt { get; set; }
}
