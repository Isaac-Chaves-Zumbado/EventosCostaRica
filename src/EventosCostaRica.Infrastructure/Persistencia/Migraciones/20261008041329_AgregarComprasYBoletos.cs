using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventosCostaRica.Infrastructure.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarComprasYBoletos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Compras",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Codigo = table.Column<string>(type: "TEXT", maxLength: 12, nullable: false),
                    CompradorId = table.Column<Guid>(type: "TEXT", nullable: false),
                    EventoId = table.Column<int>(type: "INTEGER", nullable: false),
                    FechaCompra = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Total = table.Column<int>(type: "INTEGER", nullable: false),
                    TokenIdempotencia = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Compras", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Compras_AspNetUsers_CompradorId",
                        column: x => x.CompradorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Compras_Eventos_EventoId",
                        column: x => x.EventoId,
                        principalTable: "Eventos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Boletos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    CompraId = table.Column<int>(type: "INTEGER", nullable: false),
                    EventoId = table.Column<int>(type: "INTEGER", nullable: false),
                    ZonaId = table.Column<int>(type: "INTEGER", nullable: false),
                    Fila = table.Column<int>(type: "INTEGER", nullable: false),
                    Numero = table.Column<int>(type: "INTEGER", nullable: false),
                    PrecioPagado = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Boletos", x => x.Id);
                    table.CheckConstraint("CK_Boletos_Fila", "\"Fila\" BETWEEN 1 AND 10");
                    table.CheckConstraint("CK_Boletos_Numero", "\"Numero\" BETWEEN 1 AND 10");
                    table.ForeignKey(
                        name: "FK_Boletos_Compras_CompraId",
                        column: x => x.CompraId,
                        principalTable: "Compras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Boletos_Eventos_EventoId",
                        column: x => x.EventoId,
                        principalTable: "Eventos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Boletos_Zonas_ZonaId",
                        column: x => x.ZonaId,
                        principalTable: "Zonas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Boletos_CompraId",
                table: "Boletos",
                column: "CompraId");

            migrationBuilder.CreateIndex(
                name: "IX_Boletos_EventoId_Fila_Numero",
                table: "Boletos",
                columns: new[] { "EventoId", "Fila", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Boletos_ZonaId",
                table: "Boletos",
                column: "ZonaId");

            migrationBuilder.CreateIndex(
                name: "IX_Compras_Codigo",
                table: "Compras",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Compras_CompradorId",
                table: "Compras",
                column: "CompradorId");

            migrationBuilder.CreateIndex(
                name: "IX_Compras_CompradorId_TokenIdempotencia",
                table: "Compras",
                columns: new[] { "CompradorId", "TokenIdempotencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Compras_EventoId",
                table: "Compras",
                column: "EventoId");

            migrationBuilder.CreateIndex(
                name: "IX_Compras_FechaCompra",
                table: "Compras",
                column: "FechaCompra");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Boletos");

            migrationBuilder.DropTable(
                name: "Compras");
        }
    }
}
