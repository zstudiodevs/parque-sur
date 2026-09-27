using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParqueSur.Members.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLifecycleDates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "EndedAt",
                schema: "Members",
                table: "Memberships",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                schema: "Members",
                table: "Members",
                type: "datetime2",
                nullable: true);

            // Datos anteriores (aproximados): un miembro con número de socio fue aprobado; si se sumó después de que se
            // aprobara la afiliación, se toma su alta; si no, la aprobación de la afiliación.
            migrationBuilder.Sql("""
                UPDATE m
                SET ApprovedAt = CASE
                    WHEN ms.ReviewedAt IS NULL OR m.JoinedAt > ms.ReviewedAt THEN m.JoinedAt
                    ELSE ms.ReviewedAt
                END
                FROM [Members].[Members] m
                JOIN [Members].[Memberships] ms ON ms.Id = m.MembershipId
                WHERE m.MemberNumber IS NOT NULL;
                """);

            // Las afiliaciones terminadas no cambian de estado después: su última modificación es el fin
            migrationBuilder.Sql("""
                UPDATE [Members].[Memberships]
                SET EndedAt = UpdatedAt
                WHERE Status IN ('Rejected', 'Withdrawn', 'Cancelled');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EndedAt",
                schema: "Members",
                table: "Memberships");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                schema: "Members",
                table: "Members");
        }
    }
}
