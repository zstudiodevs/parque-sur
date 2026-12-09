using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParqueSur.Members.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSportCommittees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SportCommitteeAssignments",
                schema: "Members",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    SportId = table.Column<Guid>(type: "uuid", nullable: false),
                    From = table.Column<DateOnly>(type: "date", nullable: false),
                    To = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SportCommitteeAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SportCommitteeAssignments_Members_MemberId",
                        column: x => x.MemberId,
                        principalSchema: "Members",
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SportCommitteeAssignments_MemberId_SportId",
                schema: "Members",
                table: "SportCommitteeAssignments",
                columns: new[] { "MemberId", "SportId" },
                unique: true,
                filter: "\"To\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SportCommitteeAssignments_SportId",
                schema: "Members",
                table: "SportCommitteeAssignments",
                column: "SportId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SportCommitteeAssignments",
                schema: "Members");
        }
    }
}
