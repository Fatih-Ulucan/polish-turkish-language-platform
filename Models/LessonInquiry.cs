namespace TurczeZWiktoria.Models;

public class LessonInquiry
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string ContactHandle { get; set; } = string.Empty;
    public string Goal { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}