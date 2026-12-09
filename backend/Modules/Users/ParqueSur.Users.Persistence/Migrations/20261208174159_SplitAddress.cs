using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParqueSur.Users.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SplitAddress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Address",
                schema: "Users",
                table: "AspNetUsers",
                newName: "Street");

            migrationBuilder.AddColumn<string>(
                name: "StreetNumber",
                schema: "Users",
                table: "AspNetUsers",
                type: "character varying(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Unit",
                schema: "Users",
                table: "AspNetUsers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Vuelve a juntar número y departamento en la dirección antes de borrar sus columnas
            migrationBuilder.Sql("""
                UPDATE "Users"."AspNetUsers"
                SET "Street" = left("Street" || coalesce(' ' || "StreetNumber", '') || coalesce(' - ' || "Unit", ''), 100);
                """);

            migrationBuilder.DropColumn(
                name: "StreetNumber",
                schema: "Users",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "Unit",
                schema: "Users",
                table: "AspNetUsers");

            migrationBuilder.RenameColumn(
                name: "Street",
                schema: "Users",
                table: "AspNetUsers",
                newName: "Address");
        }
    }
}
