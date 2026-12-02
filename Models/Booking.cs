using System.ComponentModel.DataAnnotations;

namespace TurczeZWiktoria.Models;

public class Booking
{
    public int Id { get; set; }

    [Required]
    public int AvailableSlotId { get; set; }
    public AvailableSlot? AvailableSlot { get; set; }

    [Required]
    public DateOnly BookingDate { get; set; }

    [Required]
    public TimeOnly StartTime { get; set; }

    [Required]
    public int DurationMinutes { get; set; } 

    [Required, MaxLength(120)]
    public string StudentName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(180)]
    public string StudentEmail { get; set; } = string.Empty;

    [MaxLength(120)]
    public string? ContactHandle { get; set; } 

    [MaxLength(120)]
    public string Goal { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Notes { get; set; }

    public bool IsConfirmed { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public TimeOnly EndTime => StartTime.AddMinutes(DurationMinutes);
}