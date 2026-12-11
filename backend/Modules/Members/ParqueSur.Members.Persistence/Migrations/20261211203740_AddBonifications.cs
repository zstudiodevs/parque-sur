using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParqueSur.Members.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBonifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsBonified",
                schema: "Members",
                table: "Plans",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "BonifiedAt",
                schema: "Members",
                table: "Enrollments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BonifiedByUserId",
                schema: "Members",
                table: "Enrollments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsBonified",
                schema: "Members",
                table: "Enrollments",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsBonified",
                schema: "Members",
                table: "Plans");

            migrationBuilder.DropColumn(
                name: "BonifiedAt",
                schema: "Members",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "BonifiedByUserId",
                schema: "Members",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "IsBonified",
                schema: "Members",
                table: "Enrollments");
        }
    }
}
