using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventosCostaRica.Infrastructure.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarBusquedaNormalizadaUsuarios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BusquedaNormalizada",
                table: "AspNetUsers",
                type: "TEXT",
                maxLength: 400,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BusquedaNormalizada",
                table: "AspNetUsers");
        }
    }
}
