using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TurczeZWiktoria.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LessonInquiries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FullName = table.Column<string>(type: "text", nullable: false),
                    ContactHandle = table.Column<string>(type: "text", nullable: false),
                    Goal = table.Column<string>(type: "text", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonInquiries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PricingPackages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Title = table.Column<string>(type: "text", nullable: false),
                    DurationMinutes = table.Column<int>(type: "integer", nullable: false),
                    PricePln = table.Column<decimal>(type: "numeric", nullable: false),
                    Subtitle = table.Column<string>(type: "text", nullable: false),
                    IsPopular = table.Column<bool>(type: "boolean", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PricingPackages", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "PricingPackages",
                columns: new[] { "Id", "DurationMinutes", "IsPopular", "PricePln", "SortOrder", "Subtitle", "Title" },
                values: new object[,]
                {
                    { 1, 30, false, 40m, 1, "Poznajemy się, sprawdzamy Twój start i ustalamy plan działania.", "Lekcja próbna" },
                    { 2, 45, false, 90m, 2, "90 PLN / lekcja — elastyczna forma nauki w Twoim tempie.", "Pojedyncze zajęcia" },
                    { 3, 60, false, 100m, 3, "100 PLN / lekcja — pełna godzina rozmowy i praktyki.", "Pojedyncze zajęcia" },
                    { 4, 60, true, 340m, 4, "4 × 60 min (85 PLN / lekcja) — najczęściej wybierany na regularny start i pierwsze wyraźne efekty.", "Pakiet Miesięczny – 4 lekcje" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LessonInquiries");

            migrationBuilder.DropTable(
                name: "PricingPackages");
        }
    }
}
