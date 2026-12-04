using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class L2ReferentielsEtAtomicite : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AgenceId",
                table: "Ceremonies",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-0000000000a1"));

            migrationBuilder.AddColumn<Guid>(
                name: "EquipeId",
                table: "Ceremonies",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("22222222-2222-2222-2222-222222222222"));

            migrationBuilder.CreateTable(
                name: "AgendaMutexes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Revision = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgendaMutexes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Equipes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Code = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    AgenceId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Equipes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Equipes_Agences_AgenceId",
                        column: x => x.AgenceId,
                        principalTable: "Agences",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TypesCeremonie",
                columns: table => new
                {
                    Code = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TypesCeremonie", x => x.Code);
                });

            migrationBuilder.InsertData(
                table: "AgendaMutexes",
                columns: new[] { "Id", "Revision" },
                values: new object[] { 1, 0L });

            migrationBuilder.UpdateData(
                table: "Ceremonies",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-0000-0000-0000-000000000001"),
                columns: new[] { "AgenceId", "EquipeId" },
                values: new object[] { new Guid("00000000-0000-0000-0000-0000000000a1"), new Guid("22222222-2222-2222-2222-222222222222") });

            migrationBuilder.UpdateData(
                table: "Ceremonies",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-0000-0000-0000-000000000002"),
                columns: new[] { "AgenceId", "EquipeId" },
                values: new object[] { new Guid("00000000-0000-0000-0000-0000000000a1"), new Guid("22222222-2222-2222-2222-222222222222") });

            migrationBuilder.UpdateData(
                table: "Ceremonies",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-0000-0000-0000-000000000003"),
                columns: new[] { "AgenceId", "EquipeId" },
                values: new object[] { new Guid("00000000-0000-0000-0000-0000000000a1"), new Guid("22222222-2222-2222-2222-222222222222") });

            migrationBuilder.InsertData(
                table: "Equipes",
                columns: new[] { "Id", "AgenceId", "Code" },
                values: new object[] { new Guid("22222222-2222-2222-2222-222222222222"), new Guid("00000000-0000-0000-0000-0000000000a1"), "EQ-PARIS-A" });

            migrationBuilder.InsertData(
                table: "TypesCeremonie",
                column: "Code",
                values: new object[]
                {
                    "Baptême",
                    "Mariage",
                    "Obsèques"
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ceremonies_AgenceId",
                table: "Ceremonies",
                column: "AgenceId");

            migrationBuilder.CreateIndex(
                name: "IX_Ceremonies_EquipeId_DebutUtc",
                table: "Ceremonies",
                columns: new[] { "EquipeId", "DebutUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Ceremonies_Type",
                table: "Ceremonies",
                column: "Type");

            migrationBuilder.CreateIndex(
                name: "IX_Equipes_AgenceId",
                table: "Equipes",
                column: "AgenceId");

            migrationBuilder.AddForeignKey(
                name: "FK_Ceremonies_Agences_AgenceId",
                table: "Ceremonies",
                column: "AgenceId",
                principalTable: "Agences",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Ceremonies_Equipes_EquipeId",
                table: "Ceremonies",
                column: "EquipeId",
                principalTable: "Equipes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Ceremonies_TypesCeremonie_Type",
                table: "Ceremonies",
                column: "Type",
                principalTable: "TypesCeremonie",
                principalColumn: "Code",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Ceremonies_Agences_AgenceId",
                table: "Ceremonies");

            migrationBuilder.DropForeignKey(
                name: "FK_Ceremonies_Equipes_EquipeId",
                table: "Ceremonies");

            migrationBuilder.DropForeignKey(
                name: "FK_Ceremonies_TypesCeremonie_Type",
                table: "Ceremonies");

            migrationBuilder.DropTable(
                name: "AgendaMutexes");

            migrationBuilder.DropTable(
                name: "Equipes");

            migrationBuilder.DropTable(
                name: "TypesCeremonie");

            migrationBuilder.DropIndex(
                name: "IX_Ceremonies_AgenceId",
                table: "Ceremonies");

            migrationBuilder.DropIndex(
                name: "IX_Ceremonies_EquipeId_DebutUtc",
                table: "Ceremonies");

            migrationBuilder.DropIndex(
                name: "IX_Ceremonies_Type",
                table: "Ceremonies");

            migrationBuilder.DropColumn(
                name: "AgenceId",
                table: "Ceremonies");

            migrationBuilder.DropColumn(
                name: "EquipeId",
                table: "Ceremonies");
        }
    }
}
