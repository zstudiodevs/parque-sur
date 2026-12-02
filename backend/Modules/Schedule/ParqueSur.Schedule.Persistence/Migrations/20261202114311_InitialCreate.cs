using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParqueSur.Schedule.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Schedule");

            migrationBuilder.CreateTable(
                name: "Matches",
                schema: "Schedule",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SportId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    MeetAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Opponent = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsHome = table.Column<bool>(type: "boolean", nullable: false),
                    Location = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReminderSentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Matches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TrainingSlots",
                schema: "Schedule",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SportId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    DayOfWeek = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Location = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrainingSlots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MatchCallups",
                schema: "Schedule",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    Response = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    RespondedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RespondedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MatchCallups", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MatchCallups_Matches_MatchId",
                        column: x => x.MatchId,
                        principalSchema: "Schedule",
                        principalTable: "Matches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TrainingCancellations",
                schema: "Schedule",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SlotId = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CancelledByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrainingCancellations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TrainingCancellations_TrainingSlots_SlotId",
                        column: x => x.SlotId,
                        principalSchema: "Schedule",
                        principalTable: "TrainingSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MatchCallups_MatchId_MemberId",
                schema: "Schedule",
                table: "MatchCallups",
                columns: new[] { "MatchId", "MemberId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MatchCallups_MemberId",
                schema: "Schedule",
                table: "MatchCallups",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_Matches_CategoryId_StartsAt",
                schema: "Schedule",
                table: "Matches",
                columns: new[] { "CategoryId", "StartsAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Matches_StartsAt",
                schema: "Schedule",
                table: "Matches",
                column: "StartsAt");

            migrationBuilder.CreateIndex(
                name: "IX_TrainingCancellations_SlotId_Date",
                schema: "Schedule",
                table: "TrainingCancellations",
                columns: new[] { "SlotId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TrainingSlots_CategoryId",
                schema: "Schedule",
                table: "TrainingSlots",
                column: "CategoryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MatchCallups",
                schema: "Schedule");

            migrationBuilder.DropTable(
                name: "TrainingCancellations",
                schema: "Schedule");

            migrationBuilder.DropTable(
                name: "Matches",
                schema: "Schedule");

            migrationBuilder.DropTable(
                name: "TrainingSlots",
                schema: "Schedule");
        }
    }
}
