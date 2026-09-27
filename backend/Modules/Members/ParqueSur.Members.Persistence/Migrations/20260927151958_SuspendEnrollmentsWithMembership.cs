using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParqueSur.Members.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SuspendEnrollmentsWithMembership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Enrollments_MemberId_SportId",
                schema: "Members",
                table: "Enrollments");

            migrationBuilder.AddColumn<string>(
                name: "SuspendedFromStatus",
                schema: "Members",
                table: "Enrollments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            // Las afiliaciones que ya estaban suspendidas suspenden sus inscripciones vivas (regla nueva)
            migrationBuilder.Sql("""
                UPDATE e
                SET e.[SuspendedFromStatus] = e.[Status], e.[Status] = N'Suspended'
                FROM [Members].[Enrollments] e
                INNER JOIN [Members].[Members] m ON m.[Id] = e.[MemberId]
                INNER JOIN [Members].[Memberships] ms ON ms.[Id] = m.[MembershipId]
                WHERE ms.[Status] = N'Suspended' AND e.[Status] IN (N'Pending', N'Active');
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_MemberId_SportId",
                schema: "Members",
                table: "Enrollments",
                columns: new[] { "MemberId", "SportId" },
                unique: true,
                filter: "[Status] IN ('Pending', 'Active', 'Suspended')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Enrollments_MemberId_SportId",
                schema: "Members",
                table: "Enrollments");

            migrationBuilder.Sql("""
                UPDATE [Members].[Enrollments]
                SET [Status] = [SuspendedFromStatus]
                WHERE [Status] = N'Suspended' AND [SuspendedFromStatus] IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "SuspendedFromStatus",
                schema: "Members",
                table: "Enrollments");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_MemberId_SportId",
                schema: "Members",
                table: "Enrollments",
                columns: new[] { "MemberId", "SportId" },
                unique: true,
                filter: "[Status] IN ('Pending', 'Active')");
        }
    }
}
