namespace TurczeZWiktoria.Models;

public class AvailableSlot
{
    public int Id { get; set; }
    public DayOfWeek DayOfWeek { get; set; }

    public int StartMinutes { get; set; }

    public int EndMinutes { get; set; }

    public bool IsActive { get; set; } = true;

    public static string FormatMinutes(int totalMinutes)
    {
        var h = totalMinutes / 60;
        var m = totalMinutes % 60;
        return $"{h:00}:{m:00}";
    }

    public static int ParseTimeString(string hhmm)
    {
        var parts = hhmm.Split(':');
        if (parts.Length == 2 && int.TryParse(parts[0], out var h) && int.TryParse(parts[1], out var m))
            return h * 60 + m;
        return 0;
    }
}