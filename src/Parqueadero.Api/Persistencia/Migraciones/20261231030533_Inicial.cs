using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Parqueadero.Api.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Tarifas",
                columns: table => new
                {
                    Tipo = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ValorHora = table.Column<decimal>(type: "TEXT", nullable: false),
                    ValorMaximoDia = table.Column<decimal>(type: "TEXT", nullable: false),
                    MinutosGracia = table.Column<int>(type: "INTEGER", nullable: false),
                    Cupos = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tarifas", x => x.Tipo);
                });

            migrationBuilder.CreateTable(
                name: "Tickets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Placa = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    Tipo = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    IngresoUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SalidaUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ValorPagado = table.Column<decimal>(type: "TEXT", nullable: true),
                    ValorHora = table.Column<decimal>(type: "TEXT", nullable: false),
                    ValorMaximoDia = table.Column<decimal>(type: "TEXT", nullable: false),
                    MinutosGracia = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tickets", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_Placa",
                table: "Tickets",
                column: "Placa",
                unique: true,
                filter: "\"SalidaUtc\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_SalidaUtc",
                table: "Tickets",
                column: "SalidaUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Tarifas");

            migrationBuilder.DropTable(
                name: "Tickets");
        }
    }
}
