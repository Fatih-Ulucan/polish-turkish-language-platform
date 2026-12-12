using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TurczeZWiktoria.Data;
using TurczeZWiktoria.Models;
using TurczeZWiktoria.Services;

namespace TurczeZWiktoria.Pages;

public record SlotOptionItem(
    int SlotId,
    DateOnly Date,
    int StartMinutes,
    int EndMinutes,
    int DurationMinutes,
    bool IsAvailable,
    bool IsBooked
)
{
    public string StartFormatted => AvailableSlot.FormatMinutes(StartMinutes);
    public string EndFormatted => AvailableSlot.FormatMinutes(EndMinutes);
}

public record SelectedSlotDto(int SlotId, string Date, int StartMinutes, int DurationMinutes);

public class IndexModel : PageModel
{
    private readonly TutoringDbContext _context;
    private readonly IEmailNotificationService _emailService;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(
        TutoringDbContext context,
        IEmailNotificationService emailService,
        ILogger<IndexModel> logger)
    {
        _context = context;
        _emailService = emailService;
        _logger = logger;
    }

    public List<PricingPackage> Packages { get; set; } = [];
    public List<DateOnly> WeekDays { get; set; } = [];
    public List<int> HalfHourRows { get; set; } = [];
    public List<SlotOptionItem> QuarterSlots { get; set; } = [];
    public List<Review> Reviews { get; set; } = [];

    [BindProperty(SupportsGet = true)]
    public int SelectedDuration { get; set; } = 60;

    [BindProperty(SupportsGet = true)]
    public int WeekOffset { get; set; } = 0;

    [BindProperty]
    public string SelectedSlotsJson { get; set; } = "[]";

    [BindProperty]
    public string StudentName { get; set; } = string.Empty;

    [BindProperty]
    public string StudentEmail { get; set; } = string.Empty;

    [BindProperty]
    public string Goal { get; set; } = string.Empty;

    [BindProperty]
    public string? Notes { get; set; }

    [BindProperty]
    public string NewReviewName { get; set; } = string.Empty;

    [BindProperty]
    public int NewReviewLessonsTaken { get; set; } = 1;

    [BindProperty]
    public int NewReviewRating { get; set; } = 5;

    [BindProperty]
    public string NewReviewComment { get; set; } = string.Empty;

    [TempData]
    public string? ReviewSuccessMessage { get; set; }

    [TempData]
    public string? ReviewErrorMessage { get; set; }

    public string? BookingSuccessMessage { get; set; }
    public string? BookingErrorMessage { get; set; }

    public async Task OnGetAsync()
    {
        if (SelectedDuration is not (30 or 45 or 60))
            SelectedDuration = 60;

        await LoadPageDataAsync(SelectedDuration, WeekOffset);
    }

    public async Task<IActionResult> OnPostAddReviewAsync()
    {
        if (SelectedDuration is not (30 or 45 or 60))
            SelectedDuration = 60;

        if (string.IsNullOrWhiteSpace(NewReviewName) || string.IsNullOrWhiteSpace(NewReviewComment))
        {
            ReviewErrorMessage = "Wypełnij imię oraz treść opinii.";
            return Redirect($"/?SelectedDuration={SelectedDuration}&WeekOffset={WeekOffset}#opinie");
        }

        _context.Reviews.Add(new Review
        {
            AuthorName = NewReviewName.Trim(),
            LessonsTaken = Math.Max(0, NewReviewLessonsTaken),
            Rating = Math.Clamp(NewReviewRating, 1, 5),
            Comment = NewReviewComment.Trim(),
            ReviewDate = DateTime.UtcNow,
            IsPublished = true
        });

        await _context.SaveChangesAsync();
        ReviewSuccessMessage = "Dziękujemy! Twoja opinia została zapisana.";
        return Redirect($"/?SelectedDuration={SelectedDuration}&WeekOffset={WeekOffset}#opinie");
    }

    public async Task<IActionResult> OnPostBookAsync()
    {
        List<SelectedSlotDto>? items;
        try
        {
            items = JsonSerializer.Deserialize<List<SelectedSlotDto>>(
                SelectedSlotsJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch
        {
            items = null;
        }

        if (items is null || items.Count == 0)
        {
            BookingErrorMessage = "Wybierz przynajmniej jeden termin z tabeli.";
            await LoadPageDataAsync(SelectedDuration, WeekOffset);
            return Page();
        }

        if (string.IsNullOrWhiteSpace(StudentName) || string.IsNullOrWhiteSpace(StudentEmail))
        {
            BookingErrorMessage = "Podaj imię i nazwisko oraz adres e-mail.";
            await LoadPageDataAsync(SelectedDuration, WeekOffset);
            return Page();
        }

        var createdBookings = new List<Booking>();

        foreach (var item in items)
        {
            if (item.DurationMinutes is not (30 or 45 or 60))
                continue;

            if (!DateOnly.TryParse(item.Date, out var bookingDate))
            {
                BookingErrorMessage = "Nieprawidłowy format daty.";
                await LoadPageDataAsync(SelectedDuration, WeekOffset);
                return Page();
            }

            var slot = await _context.AvailableSlots.FindAsync(item.SlotId);
            if (slot is null || !slot.IsActive || bookingDate.DayOfWeek != slot.DayOfWeek)
            {
                BookingErrorMessage = $"Termin {item.Date} {AvailableSlot.FormatMinutes(item.StartMinutes)} nie jest już dostępny.";
                await LoadPageDataAsync(SelectedDuration, WeekOffset);
                return Page();
            }

            var proposedEndMin = item.StartMinutes + item.DurationMinutes;
            if (item.StartMinutes < slot.StartMinutes || proposedEndMin > slot.EndMinutes)
            {
                BookingErrorMessage = $"Wybrana godzina ({AvailableSlot.FormatMinutes(item.StartMinutes)}) wykracza poza dostępny przedział.";
                await LoadPageDataAsync(SelectedDuration, WeekOffset);
                return Page();
            }

            var existingSameDay = await _context.Bookings
                .Where(b => b.BookingDate == bookingDate)
                .ToListAsync();

            bool overlaps = existingSameDay.Any(b =>
            {
                var bStart = b.StartTime.Hour * 60 + b.StartTime.Minute;
                var bEnd = bStart + b.DurationMinutes;
                return item.StartMinutes < bEnd && proposedEndMin > bStart;
            });

            if (overlaps)
            {
                BookingErrorMessage = $"Termin {item.Date} {AvailableSlot.FormatMinutes(item.StartMinutes)} jest już zajęty.";
                await LoadPageDataAsync(SelectedDuration, WeekOffset);
                return Page();
            }

            var startTimeObj = new TimeOnly(item.StartMinutes / 60, item.StartMinutes % 60);

            var newBooking = new Booking
            {
                AvailableSlotId = slot.Id,
                BookingDate = bookingDate,
                StartTime = startTimeObj,
                DurationMinutes = item.DurationMinutes,
                StudentName = StudentName.Trim(),
                StudentEmail = StudentEmail.Trim(),
                Goal = Goal,
                Notes = Notes,
                CreatedAt = DateTime.UtcNow
            };

            _context.Bookings.Add(newBooking);
            await _context.SaveChangesAsync();
            createdBookings.Add(newBooking);
        }

        if (createdBookings.Count == 0)
        {
            BookingErrorMessage = "Nie udało się utworzyć rezerwacji dla wybranych terminów.";
            await LoadPageDataAsync(SelectedDuration, WeekOffset);
            return Page();
        }

        try
        {
            await _emailService.SendBookingConfirmationAsync(createdBookings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nie udało się wysłać e-maila potwierdzającego dla {Count} rezerwacji.", createdBookings.Count);
        }

        var summaries = createdBookings.Select(b =>
            $"{b.BookingDate:yyyy-MM-dd} {b.StartTime:HH:mm} ({b.DurationMinutes} min)");

        BookingSuccessMessage = $"Zarezerwowano ({createdBookings.Count}): " + string.Join(", ", summaries);
        StudentName = string.Empty;
        StudentEmail = string.Empty;
        Notes = string.Empty;
        SelectedSlotsJson = "[]";

        await LoadPageDataAsync(SelectedDuration, WeekOffset);
        return Page();
    }

    private async Task LoadPageDataAsync(int duration, int weekOffset)
    {
        Packages = await _context.PricingPackages
            .OrderBy(p => p.SortOrder)
            .ToListAsync();

        Reviews = await _context.Reviews
            .Where(r => r.IsPublished)
            .OrderByDescending(r => r.ReviewDate)
            .ThenByDescending(r => r.Id)
            .ToListAsync();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var startOfWeek = today.AddDays(weekOffset * 7);
        WeekDays = Enumerable.Range(0, 7).Select(i => startOfWeek.AddDays(i)).ToList();

        HalfHourRows = Enumerable.Range(0, 48).Select(i => i * 30).ToList();
        var allQuarters = Enumerable.Range(0, 96).Select(i => i * 15).ToList();

        var activeWeeklySlots = await _context.AvailableSlots
            .Where(s => s.IsActive)
            .ToListAsync();

        var weekStart = WeekDays.First();
        var weekEnd = WeekDays.Last();

        var booked = await _context.Bookings
            .Where(b => b.BookingDate >= weekStart && b.BookingDate <= weekEnd)
            .ToListAsync();

        var list = new List<SlotOptionItem>();

        foreach (var day in WeekDays)
        {
            var daySlots = activeWeeklySlots.Where(s => s.DayOfWeek == day.DayOfWeek).ToList();

            foreach (var qMin in allQuarters)
            {
                var endCandidateMin = qMin + duration;
                var matchingSlot = daySlots.FirstOrDefault(s =>
                    qMin >= s.StartMinutes && endCandidateMin <= s.EndMinutes);

                if (matchingSlot is null) continue;

                bool isBooked = booked.Any(b =>
                {
                    if (b.BookingDate != day) return false;
                    var bStart = b.StartTime.Hour * 60 + b.StartTime.Minute;
                    var bEnd = bStart + b.DurationMinutes;
                    return qMin < bEnd && endCandidateMin > bStart;
                });

                bool isPast = day < today;

                list.Add(new SlotOptionItem(
                    SlotId: matchingSlot.Id,
                    Date: day,
                    StartMinutes: qMin,
                    EndMinutes: endCandidateMin,
                    DurationMinutes: duration,
                    IsAvailable: !isBooked && !isPast,
                    IsBooked: isBooked
                ));
            }
        }

        QuarterSlots = list;
    }
}