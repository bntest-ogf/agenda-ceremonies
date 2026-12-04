using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Api.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class Initiale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Agences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Nom = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    FuseauIana = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Agences", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Salles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Nom = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    AgenceId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Salles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Salles_Agences_AgenceId",
                        column: x => x.AgenceId,
                        principalTable: "Agences",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Ceremonies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ReferenceDossier = table.Column<string>(type: "TEXT", maxLength: 13, nullable: false),
                    Type = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    SalleId = table.Column<Guid>(type: "TEXT", nullable: false),
                    DebutUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DureeMinutes = table.Column<int>(type: "INTEGER", nullable: false),
                    Statut = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ceremonies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ceremonies_Salles_SalleId",
                        column: x => x.SalleId,
                        principalTable: "Salles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Agences",
                columns: new[] { "Id", "FuseauIana", "Nom" },
                values: new object[] { new Guid("00000000-0000-0000-0000-0000000000a1"), "Europe/Paris", "Agence Paris (fictive)" });

            migrationBuilder.InsertData(
                table: "Salles",
                columns: new[] { "Id", "AgenceId", "Nom" },
                values: new object[] { new Guid("11111111-1111-1111-1111-111111111111"), new Guid("00000000-0000-0000-0000-0000000000a1"), "Salle A (fictive)" });

            migrationBuilder.InsertData(
                table: "Ceremonies",
                columns: new[] { "Id", "DebutUtc", "DureeMinutes", "ReferenceDossier", "SalleId", "Statut", "Type" },
                values: new object[,]
                {
                    { new Guid("aaaaaaaa-0000-0000-0000-000000000001"), new DateTime(2026, 12, 1, 9, 0, 0, 0, DateTimeKind.Utc), 60, "DOS-2026-0412", new Guid("11111111-1111-1111-1111-111111111111"), "Confirmee", "Mariage" },
                    { new Guid("aaaaaaaa-0000-0000-0000-000000000002"), new DateTime(2026, 12, 2, 14, 0, 0, 0, DateTimeKind.Utc), 90, "DOS-2026-0413", new Guid("11111111-1111-1111-1111-111111111111"), "AConfirmer", "Obsèques" },
                    { new Guid("aaaaaaaa-0000-0000-0000-000000000003"), new DateTime(2026, 12, 3, 10, 0, 0, 0, DateTimeKind.Utc), 45, "DOS-2026-0414", new Guid("11111111-1111-1111-1111-111111111111"), "Annulee", "Baptême" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ceremonies_SalleId_DebutUtc",
                table: "Ceremonies",
                columns: new[] { "SalleId", "DebutUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Salles_AgenceId",
                table: "Salles",
                column: "AgenceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Ceremonies");

            migrationBuilder.DropTable(
                name: "Salles");

            migrationBuilder.DropTable(
                name: "Agences");
        }
    }
}
