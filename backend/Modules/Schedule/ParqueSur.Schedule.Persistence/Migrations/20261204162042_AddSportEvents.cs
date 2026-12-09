using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParqueSur.Schedule.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSportEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SportEvents",
                schema: "Schedule",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SportId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    StartsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Location = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SportEventCategories",
                schema: "Schedule",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportEventCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SportEventCategories_SportEvents_EventId",
                        column: x => x.EventId,
                        principalSchema: "Schedule",
                        principalTable: "SportEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SportEventResponses",
                schema: "Schedule",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    Response = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    RespondedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RespondedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportEventResponses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SportEventResponses_SportEvents_EventId",
                        column: x => x.EventId,
                        principalSchema: "Schedule",
                        principalTable: "SportEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SportEventCategories_CategoryId",
                schema: "Schedule",
                table: "SportEventCategories",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_SportEventCategories_EventId_CategoryId",
                schema: "Schedule",
                table: "SportEventCategories",
                columns: new[] { "EventId", "CategoryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SportEventResponses_EventId_MemberId",
                schema: "Schedule",
                table: "SportEventResponses",
                columns: new[] { "EventId", "MemberId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SportEvents_SportId_StartsAt",
                schema: "Schedule",
                table: "SportEvents",
                columns: new[] { "SportId", "StartsAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SportEventCategories",
                schema: "Schedule");

            migrationBuilder.DropTable(
                name: "SportEventResponses",
                schema: "Schedule");

            migrationBuilder.DropTable(
                name: "SportEvents",
                schema: "Schedule");
        }
    }
}
