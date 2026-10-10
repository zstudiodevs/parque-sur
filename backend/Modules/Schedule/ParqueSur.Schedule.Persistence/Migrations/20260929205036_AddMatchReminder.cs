using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParqueSur.Schedule.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchReminder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ReminderSentAt",
                schema: "Schedule",
                table: "Matches",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReminderSentAt",
                schema: "Schedule",
                table: "Matches");
        }
    }
}
