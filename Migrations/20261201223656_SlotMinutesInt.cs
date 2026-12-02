using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TurczeZWiktoria.Migrations
{
    /// <inheritdoc />
    public partial class SlotMinutesInt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EndTime",
                table: "AvailableSlots");

            migrationBuilder.DropColumn(
                name: "StartTime",
                table: "AvailableSlots");

            migrationBuilder.AddColumn<int>(
                name: "EndMinutes",
                table: "AvailableSlots",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "StartMinutes",
                table: "AvailableSlots",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EndMinutes",
                table: "AvailableSlots");

            migrationBuilder.DropColumn(
                name: "StartMinutes",
                table: "AvailableSlots");

            migrationBuilder.AddColumn<TimeOnly>(
                name: "EndTime",
                table: "AvailableSlots",
                type: "time without time zone",
                nullable: false,
                defaultValue: new TimeOnly(0, 0, 0));

            migrationBuilder.AddColumn<TimeOnly>(
                name: "StartTime",
                table: "AvailableSlots",
                type: "time without time zone",
                nullable: false,
                defaultValue: new TimeOnly(0, 0, 0));
        }
    }
}
