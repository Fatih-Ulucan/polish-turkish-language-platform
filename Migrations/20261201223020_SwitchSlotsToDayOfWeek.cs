using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TurczeZWiktoria.Migrations
{
    /// <inheritdoc />
    public partial class SwitchSlotsToDayOfWeek : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SlotDate",
                table: "AvailableSlots");

            migrationBuilder.AddColumn<int>(
                name: "DayOfWeek",
                table: "AvailableSlots",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DayOfWeek",
                table: "AvailableSlots");

            migrationBuilder.AddColumn<DateOnly>(
                name: "SlotDate",
                table: "AvailableSlots",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));
        }
    }
}
