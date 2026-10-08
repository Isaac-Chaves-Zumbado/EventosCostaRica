using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventosCostaRica.Infrastructure.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarEventosYCategorias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Categorias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    NombreNormalizado = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Activa = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categorias", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Eventos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    NombreNormalizado = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Descripcion = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    FechaInicio = table.Column<DateTime>(type: "TEXT", nullable: false),
                    FechaDia = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Lugar = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    BusquedaNormalizada = table.Column<string>(type: "TEXT", maxLength: 400, nullable: false),
                    CategoriaId = table.Column<int>(type: "INTEGER", nullable: false),
                    RutaBanner = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    Filas = table.Column<int>(type: "INTEGER", nullable: false),
                    AsientosPorFila = table.Column<int>(type: "INTEGER", nullable: false),
                    EstadoAdministrado = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Reprogramado = table.Column<bool>(type: "INTEGER", nullable: false),
                    FechaOriginal = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LugarOriginal = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Eliminado = table.Column<bool>(type: "INTEGER", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "TEXT", nullable: true),
                    FechaCancelacion = table.Column<DateTime>(type: "TEXT", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Eventos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Eventos_Categorias_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Zonas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EventoId = table.Column<int>(type: "INTEGER", nullable: false),
                    Nombre = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    FilaInicial = table.Column<int>(type: "INTEGER", nullable: false),
                    FilaFinal = table.Column<int>(type: "INTEGER", nullable: false),
                    Precio = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Zonas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Zonas_Eventos_EventoId",
                        column: x => x.EventoId,
                        principalTable: "Eventos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Categorias_NombreNormalizado",
                table: "Categorias",
                column: "NombreNormalizado",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Eventos_CategoriaId",
                table: "Eventos",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Eventos_EstadoAdministrado_Eliminado_FechaInicio",
                table: "Eventos",
                columns: new[] { "EstadoAdministrado", "Eliminado", "FechaInicio" });

            migrationBuilder.CreateIndex(
                name: "IX_Eventos_NombreNormalizado_FechaDia",
                table: "Eventos",
                columns: new[] { "NombreNormalizado", "FechaDia" },
                unique: true,
                filter: "\"EstadoAdministrado\" <> 'Cancelado' AND \"Eliminado\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Zonas_EventoId",
                table: "Zonas",
                column: "EventoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Zonas");

            migrationBuilder.DropTable(
                name: "Eventos");

            migrationBuilder.DropTable(
                name: "Categorias");
        }
    }
}
