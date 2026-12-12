using Microsoft.EntityFrameworkCore;
using TurczeZWiktoria.Models;

namespace TurczeZWiktoria.Data;

public class TutoringDbContext : DbContext
{
    public TutoringDbContext(DbContextOptions<TutoringDbContext> options) : base(options) { }

    public DbSet<PricingPackage> PricingPackages => Set<PricingPackage>();
    public DbSet<LessonInquiry> LessonInquiries => Set<LessonInquiry>();
    public DbSet<AvailableSlot> AvailableSlots => Set<AvailableSlot>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PricingPackage>().HasData(
            new PricingPackage
            {
                Id = 1,
                Title = "Lekcja próbna",
                DurationMinutes = 30,
                PricePln = 40,
                Subtitle = "Poznajemy się, sprawdzamy Twój start i ustalamy plan działania.",
                IsPopular = false,
                SortOrder = 1
            },
            new PricingPackage
            {
                Id = 2,
                Title = "Pojedyncze zajęcia",
                DurationMinutes = 45,
                PricePln = 90,
                Subtitle = "90 PLN / lekcja — elastyczna forma nauki w Twoim tempie.",
                IsPopular = false,
                SortOrder = 2
            },
            new PricingPackage
            {
                Id = 3,
                Title = "Pojedyncze zajęcia",
                DurationMinutes = 60,
                PricePln = 100,
                Subtitle = "100 PLN / lekcja — pełna godzina rozmowy i praktyki.",
                IsPopular = false,
                SortOrder = 3
            },
            new PricingPackage
            {
                Id = 4,
                Title = "Pakiet Miesięczny – 4 lekcje",
                DurationMinutes = 60,
                PricePln = 340,
                Subtitle = "4 × 60 min (85 PLN / lekcja) — najczęściej wybierany na regularny start i pierwsze wyraźne efekty.",
                IsPopular = true,
                SortOrder = 4
            }
        );
    }
}