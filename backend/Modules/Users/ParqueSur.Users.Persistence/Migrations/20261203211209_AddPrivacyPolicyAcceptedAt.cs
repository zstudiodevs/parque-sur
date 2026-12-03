using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParqueSur.Users.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPrivacyPolicyAcceptedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "PrivacyPolicyAcceptedAt",
                schema: "Users",
                table: "AspNetUsers",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PrivacyPolicyAcceptedAt",
                schema: "Users",
                table: "AspNetUsers");
        }
    }
}
