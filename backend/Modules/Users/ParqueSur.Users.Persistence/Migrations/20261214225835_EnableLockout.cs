using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ParqueSur.Users.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnableLockout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // El bloqueo por contraseñas incorrectas solo se aplica a las cuentas con LockoutEnabled: las creadas antes
            // de configurarlo lo pueden tener apagado
            migrationBuilder.Sql("""UPDATE "Users"."AspNetUsers" SET "LockoutEnabled" = true WHERE NOT "LockoutEnabled";""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Sin vuelta atrás: no se sabe qué cuentas lo tenían apagado
        }
    }
}
