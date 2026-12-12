using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using TurczeZWiktoria.Data;
using TurczeZWiktoria.Models;
using TurczeZWiktoria.Services;

namespace TurczeZWiktoria.Pages;

public class AdminModel : PageModel
{
    private const string AdminCookieName = "TurczeAdminAuth";
    private readonly TutoringDbContext _context;
    private readonly IConfiguration _config;
    private readonly IEmailNotificationService _emailService;
    private readonly ILogger<AdminModel> _logger;

    public AdminModel(
        TutoringDbContext context,
        IConfiguration config,
        IEmailNotificationService emailService,
        ILogger<AdminModel> logger)
    {
        _context = context;
        _config = config;
        _emailService = emailService;
        _logger = logger;
    }

    public bool IsAuthenticated { get; set; }
    public string? StatusMessage { get; set; }
    public string? LoginError { get; set; }

    public List<AvailableSlot> Slots { get; set; } = [];
    public List<Booking> Bookings { get; set; } = [];
    public List<Review> Reviews { get; set; } = [];
    public List<DateOnly> CalendarWeekDays { get; set; } = [];
    public List<int> CalendarHours { get; set; } = [];

    [BindProperty(SupportsGet = true)]
    public int WeekOffset { get; set; } = 0;

    [BindProperty]
    public string AdminPasswordInput { get; set; } = string.Empty;

    [BindProperty]
    public DayOfWeek NewDayOfWeek { get; set; } = DayOfWeek.Monday;

    [BindProperty]
    public TimeOnly NewStartTime { get; set; } = new(17, 0);

    [BindProperty]
    public TimeOnly NewEndTime { get; set; } = new(20, 0);

    private string ExpectedPassword => _config["AdminSettings:Password"] ?? "Wiktoria2026!";

    private bool CheckAuth()
    {
        return Request.Cookies.TryGetValue(AdminCookieName, out var val) && val == ExpectedPassword;
    }

    public async Task OnGetAsync()
    {
        IsAuthenticated = CheckAuth();
        if (IsAuthenticated)
            await LoadDataAsync();
    }

    public async Task<IActionResult> OnPostLoginAsync()
    {
        if (AdminPasswordInput == ExpectedPassword)
        {
            Response.Cookies.Append(AdminCookieName, ExpectedPassword, new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddDays(7)
            });
            return RedirectToPage();
        }

        IsAuthenticated = false;
        LoginError = "Nieprawidłowe hasło administratora.";
        return Page();
    }

    public IActionResult OnPostLogout()
    {
        Response.Cookies.Delete(AdminCookieName);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddSlotAsync()
    {
        if (!CheckAuth()) return RedirectToPage();

        var startMin = NewStartTime.Hour * 60 + NewStartTime.Minute;
        var endMin = NewEndTime.Hour * 60 + NewEndTime.Minute;

        if (endMin <= startMin)
        {
            ModelState.AddModelError(string.Empty, "Godzina zakończenia musi być późniejsza niż rozpoczęcia.");
            IsAuthenticated = true;
            await LoadDataAsync();
            return Page();
        }

        _context.AvailableSlots.Add(new AvailableSlot
        {
            DayOfWeek = NewDayOfWeek,
            StartMinutes = startMin,
            EndMinutes = endMin,
            IsActive = true
        });

        await _context.SaveChangesAsync();
        return RedirectToPage(new { WeekOffset });
    }

    public async Task<IActionResult> OnPostDeleteSlotAsync(int id)
    {
        if (!CheckAuth()) return RedirectToPage();

        var slot = await _context.AvailableSlots.FindAsync(id);
        if (slot is not null)
        {
            _context.AvailableSlots.Remove(slot);
            await _context.SaveChangesAsync();
        }
        return RedirectToPage(new { WeekOffset });
    }

    public async Task<IActionResult> OnPostConfirmBookingAsync(int id)
    {
        if (!CheckAuth()) return RedirectToPage();

        var booking = await _context.Bookings.FindAsync(id);
        if (booking is not null)
        {
            booking.IsConfirmed = true;
            await _context.SaveChangesAsync();

            try
            {
                await _emailService.SendPaymentConfirmedAsync(booking);
                StatusMessage = $"Potwierdzono rezerwację i wysłano e-mail do: {booking.StudentEmail}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Błąd podczas wysyłania e-maila potwierdzającego.");
                StatusMessage = "Rezerwacja oznaczona jako potwierdzona, ale wystąpił błąd wysyłki e-maila.";
            }
        }

        IsAuthenticated = true;
        await LoadDataAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCancelBookingAsync(int id)
    {
        if (!CheckAuth()) return RedirectToPage();

        var booking = await _context.Bookings.FindAsync(id);
        if (booking is not null)
        {
            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();
            StatusMessage = "Rezerwacja została anulowana, a termin ponownie odblokowany.";
        }

        IsAuthenticated = true;
        await LoadDataAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAddReviewAsync(
        string authorName,
        int rating,
        int lessonsTaken,
        DateTime reviewDate,
        string comment)
    {
        if (!CheckAuth()) return RedirectToPage();

        if (string.IsNullOrWhiteSpace(authorName) || string.IsNullOrWhiteSpace(comment))
        {
            ModelState.AddModelError(string.Empty, "Podaj imię ucznia oraz treść opinii.");
            IsAuthenticated = true;
            await LoadDataAsync();
            return Page();
        }

        var normalizedDate = reviewDate == default
            ? DateTime.UtcNow
            : DateTime.SpecifyKind(reviewDate.Date, DateTimeKind.Utc);

        _context.Reviews.Add(new Review
        {
            AuthorName = authorName.Trim(),
            Rating = Math.Clamp(rating, 1, 5),
            LessonsTaken = Math.Max(0, lessonsTaken),
            ReviewDate = normalizedDate,
            Comment = comment.Trim(),
            IsPublished = true
        });

        await _context.SaveChangesAsync();
        StatusMessage = "Dodano nową opinię ucznia.";
        return RedirectToPage(new { WeekOffset });
    }

    public async Task<IActionResult> OnPostUpdateReviewAsync(
        int id,
        string authorName,
        int rating,
        int lessonsTaken,
        DateTime reviewDate,
        string comment,
        bool isPublished = false)
    {
        if (!CheckAuth()) return RedirectToPage();

        var review = await _context.Reviews.FindAsync(id);
        if (review is not null)
        {
            if (!string.IsNullOrWhiteSpace(authorName))
                review.AuthorName = authorName.Trim();

            review.Rating = Math.Clamp(rating, 1, 5);
            review.LessonsTaken = Math.Max(0, lessonsTaken);

            if (reviewDate != default)
                review.ReviewDate = DateTime.SpecifyKind(reviewDate.Date, DateTimeKind.Utc);

            if (!string.IsNullOrWhiteSpace(comment))
                review.Comment = comment.Trim();

            review.IsPublished = isPublished;
            await _context.SaveChangesAsync();
            StatusMessage = $"Zaktualizowano opinię #{id}.";
        }

        return RedirectToPage(new { WeekOffset });
    }

    public async Task<IActionResult> OnPostDeleteReviewAsync(int id)
    {
        if (!CheckAuth()) return RedirectToPage();

        var review = await _context.Reviews.FindAsync(id);
        if (review is not null)
        {
            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();
            StatusMessage = $"Usunięto opinię #{id}.";
        }

        return RedirectToPage(new { WeekOffset });
    }

    private async Task LoadDataAsync()
    {
        Slots = await _context.AvailableSlots
            .Where(s => s.IsActive)
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartMinutes)
            .ToListAsync();

        Bookings = await _context.Bookings
            .OrderByDescending(b => b.BookingDate)
            .ThenBy(b => b.StartTime)
            .ToListAsync();

        Reviews = await _context.Reviews
            .OrderByDescending(r => r.ReviewDate)
            .ThenByDescending(r => r.Id)
            .ToListAsync();

        var today = DateOnly.FromDateTime(DateTime.Today);
        int diffToMonday = ((int)today.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        var monday = today.AddDays(-diffToMonday).AddDays(WeekOffset * 7);
        CalendarWeekDays = Enumerable.Range(0, 7).Select(i => monday.AddDays(i)).ToList();

        int minHour = 8;
        int maxHour = 22;
        if (Bookings.Count > 0)
        {
            minHour = Math.Min(minHour, Bookings.Min(b => b.StartTime.Hour));
            maxHour = Math.Max(maxHour, Bookings.Max(b => b.EndTime.Hour));
        }
        CalendarHours = Enumerable.Range(minHour, maxHour - minHour + 1).ToList();
    }
}