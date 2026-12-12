using System.ComponentModel.DataAnnotations;

namespace TurczeZWiktoria.Models;

public class Review
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string AuthorName { get; set; } = string.Empty;

    [Range(1, 5)]
    public int Rating { get; set; } = 5;

    [Range(0, 500)]
    public int LessonsTaken { get; set; } = 1;

    [Required, MaxLength(1000)]
    public string Comment { get; set; } = string.Empty;

    public DateTime ReviewDate { get; set; } = DateTime.UtcNow;

    public bool IsPublished { get; set; } = true;
}