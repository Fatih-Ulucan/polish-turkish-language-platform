namespace TurczeZWiktoria.Models;

public class PricingPackage
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public decimal PricePln { get; set; }
    public string Subtitle { get; set; } = string.Empty;
    public bool IsPopular { get; set; }
    public int SortOrder { get; set; }
}