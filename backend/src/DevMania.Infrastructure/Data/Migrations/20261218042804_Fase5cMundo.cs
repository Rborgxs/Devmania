using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Fase5cMundo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PetStates",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    Hunger = table.Column<int>(type: "int", nullable: false),
                    Happiness = table.Column<int>(type: "int", nullable: false),
                    HungerAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    HappinessAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    LastCaredAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    LastPlayedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PetStates", x => new { x.UserId, x.ItemId });
                    table.CheckConstraint("CK_PetStates_Happiness", "`Happiness` BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_PetStates_Hunger", "`Hunger` BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_PetStates_Inventory_UserId_ItemId",
                        columns: x => new { x.UserId, x.ItemId },
                        principalTable: "Inventory",
                        principalColumns: new[] { "UserId", "ItemId" },
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.InsertData(
                table: "Items",
                columns: new[] { "Id", "AssetUrl", "Description", "IsActive", "LayerOrder", "Name", "PriceGold", "PriceJewel", "Rarity", "Slot", "Type" },
                values: new object[,]
                {
                    { 18, null, "Dorme em cima do teclado nas horas mais erradas.", true, 0, "Gato do Terminal", 120, null, 1, 6, 2 },
                    { 19, null, "Coaxa a cada build que passa.", true, 0, "Sapo Compilador", 90, null, 1, 6, 2 },
                    { 20, null, "Pula de branch em branch sem conflito.", true, 0, "Coelho Ligeiro", 110, null, 1, 6, 2 },
                    { 21, null, "Espera o deploy terminar sem reclamar.", true, 0, "Tartaruga Paciente", 180, null, 2, 6, 2 },
                    { 22, null, "Leva seus commits até o servidor mais distante.", true, 0, "Corvo Mensageiro", 220, null, 2, 6, 2 },
                    { 23, null, "Só aparece depois da meia-noite, como os melhores bugs.", true, 0, "Morcego Noturno", 300, null, 3, 6, 2 },
                    { 24, null, "Guarda tudo o que você já viu, mesmo o que devia esquecer.", true, 0, "Slime de Cache", 260, null, 3, 6, 2 },
                    { 25, null, "Protege a branch principal de pushes apressados.", true, 0, "Grifo Guardião", null, 70, 4, 6, 2 },
                    { 26, null, "Renasce das cinzas de qualquer deploy.", true, 0, "Fênix do Rollback", null, 95, 5, 6, 2 },
                    { 27, null, "Dizem que só aparece para quem escreve testes.", true, 0, "Unicórnio de Código", null, 180, 6, 6, 2 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PetStates");

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 18);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 19);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 20);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 21);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 22);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 23);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 24);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 25);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 26);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 27);
        }
    }
}
