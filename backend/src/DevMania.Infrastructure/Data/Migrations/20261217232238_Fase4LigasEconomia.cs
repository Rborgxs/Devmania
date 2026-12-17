using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Fase4LigasEconomia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "BitsEarned",
                table: "MatchPlayers",
                type: "decimal(7,1)",
                precision: 7,
                scale: 1,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateTable(
                name: "Items",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false),
                    Description = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Slot = table.Column<int>(type: "int", nullable: false),
                    Rarity = table.Column<int>(type: "int", nullable: false),
                    PriceGold = table.Column<int>(type: "int", nullable: true),
                    PriceJewel = table.Column<int>(type: "int", nullable: true),
                    AssetUrl = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true),
                    LayerOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Items", x => x.Id);
                    table.CheckConstraint("CK_Items_Price", "(`PriceGold` IS NULL) <> (`PriceJewel` IS NULL) AND COALESCE(`PriceGold`, `PriceJewel`) > 0");
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "LeagueWeeks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    StartsAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ClosedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeagueWeeks", x => x.Id);
                    table.CheckConstraint("CK_LeagueWeeks_Period", "`EndsAt` >= `StartsAt`");
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Inventory",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false),
                    AcquiredAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inventory", x => new { x.UserId, x.ItemId });
                    table.ForeignKey(
                        name: "FK_Inventory_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Inventory_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "LeagueGroups",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    WeekId = table.Column<int>(type: "int", nullable: false),
                    League = table.Column<int>(type: "int", nullable: false),
                    Division = table.Column<int>(type: "int", nullable: false),
                    MemberCount = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ClosedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    Version = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeagueGroups", x => x.Id);
                    table.CheckConstraint("CK_LeagueGroups_Division", "`Division` BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_LeagueGroups_MemberCount", "`MemberCount` >= 0 AND (`League` = 7 OR `MemberCount` <= 30)");
                    table.ForeignKey(
                        name: "FK_LeagueGroups_LeagueWeeks_WeekId",
                        column: x => x.WeekId,
                        principalTable: "LeagueWeeks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "EquippedItems",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Slot = table.Column<int>(type: "int", nullable: false),
                    ItemId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EquippedItems", x => new { x.UserId, x.Slot });
                    table.ForeignKey(
                        name: "FK_EquippedItems_Inventory_UserId_ItemId",
                        columns: x => new { x.UserId, x.ItemId },
                        principalTable: "Inventory",
                        principalColumns: new[] { "UserId", "ItemId" },
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "LeagueGroupMembers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    WeekId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    GroupId = table.Column<long>(type: "bigint", nullable: true),
                    League = table.Column<int>(type: "int", nullable: false),
                    Division = table.Column<int>(type: "int", nullable: false),
                    Bits = table.Column<decimal>(type: "decimal(7,1)", precision: 7, scale: 1, nullable: false),
                    MatchesCounted = table.Column<int>(type: "int", nullable: false),
                    MatchesPlayed = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    FinalPosition = table.Column<int>(type: "int", nullable: true),
                    Outcome = table.Column<int>(type: "int", nullable: true),
                    OverallRatingAtClose = table.Column<double>(type: "double", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeagueGroupMembers", x => x.Id);
                    table.CheckConstraint("CK_LeagueGroupMembers_Bits", "`Bits` >= 0");
                    table.CheckConstraint("CK_LeagueGroupMembers_Division", "`Division` BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_LeagueGroupMembers_FinalPosition", "`FinalPosition` IS NULL OR `FinalPosition` >= 1");
                    table.CheckConstraint("CK_LeagueGroupMembers_Matches", "`MatchesCounted` BETWEEN 0 AND 20 AND `MatchesPlayed` >= `MatchesCounted`");
                    table.ForeignKey(
                        name: "FK_LeagueGroupMembers_LeagueGroups_GroupId",
                        column: x => x.GroupId,
                        principalTable: "LeagueGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LeagueGroupMembers_LeagueWeeks_WeekId",
                        column: x => x.WeekId,
                        principalTable: "LeagueWeeks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LeagueGroupMembers_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.InsertData(
                table: "Items",
                columns: new[] { "Id", "AssetUrl", "Description", "IsActive", "LayerOrder", "Name", "PriceGold", "PriceJewel", "Rarity", "Slot", "Type" },
                values: new object[,]
                {
                    { 1, null, "Uma lâmina forjada nas chamas do compilador.", true, 50, "Espada Flamejante", null, 45, 4, 1, 1 },
                    { 2, null, "Esmaga código legado com um golpe.", true, 50, "Martelo do Refactor", 280, null, 3, 1, 1 },
                    { 3, null, "Revela bugs ocultos no reino.", true, 50, "Cajado do Debugger", null, 90, 5, 1, 1 },
                    { 4, null, "Acerta o alvo com exatidão de tipo.", true, 50, "Arco da Precisão", 90, null, 1, 1, 1 },
                    { 5, null, "Protege contra más decisões de design.", true, 40, "Elmo do Arquiteto", 150, null, 2, 2, 1 },
                    { 6, null, "Blinda contra regressões inesperadas.", true, 30, "Armadura de Testes", 320, null, 3, 3, 1 },
                    { 7, null, "Invisível durante deploys arriscados.", true, 10, "Capa do Deploy Noturno", null, 50, 4, 4, 1 },
                    { 8, null, "Move-se rápido entre arquivos.", true, 20, "Botas do Hot Reload", 70, null, 1, 5, 1 },
                    { 9, null, "Um companheiro lendário que cospe stack traces.", true, 0, "Dragão Bebê", null, 200, 6, 6, 2 },
                    { 10, null, "Vigia seu código enquanto você dorme.", true, 0, "Lobo Sentinela", 350, null, 3, 6, 2 },
                    { 11, null, "Rápida como um algoritmo otimizado.", true, 0, "Raposa Ágil", 200, null, 2, 6, 2 },
                    { 12, null, "Sábia em todas as linguagens.", true, 0, "Coruja Arcana", null, 60, 4, 6, 2 },
                    { 13, null, "Construído com blocos de código robusto.", true, 0, "Golem de Pedra", null, 85, 5, 6, 2 },
                    { 14, null, "Aumenta sua sabedoria aparente em code review.", true, 30, "Manto do Mago Sênior", 180, null, 3, 3, 1 },
                    { 15, null, "Veste-se para produção sem conflitos.", true, 30, "Túnica do Merge Tranquilo", null, 40, 4, 3, 1 },
                    { 16, null, "Para quem tem coragem questionável.", true, 30, "Colete do Deploy de Sexta", 50, null, 1, 3, 1 },
                    { 17, null, "Um brilho que só aparece em código bem formatado.", true, 30, "Vestes do Código Limpo", null, 150, 6, 3, 1 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_EquippedItems_UserId_ItemId",
                table: "EquippedItems",
                columns: new[] { "UserId", "ItemId" });

            migrationBuilder.CreateIndex(
                name: "IX_Inventory_ItemId",
                table: "Inventory",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Items_IsActive_Type_Slot",
                table: "Items",
                columns: new[] { "IsActive", "Type", "Slot" });

            migrationBuilder.CreateIndex(
                name: "IX_LeagueGroupMembers_GroupId",
                table: "LeagueGroupMembers",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "IX_LeagueGroupMembers_UserId",
                table: "LeagueGroupMembers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_LeagueGroupMembers_WeekId_UserId",
                table: "LeagueGroupMembers",
                columns: new[] { "WeekId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeagueGroups_WeekId_League_Division",
                table: "LeagueGroups",
                columns: new[] { "WeekId", "League", "Division" });

            migrationBuilder.CreateIndex(
                name: "IX_LeagueWeeks_StartsAt",
                table: "LeagueWeeks",
                column: "StartsAt",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeagueWeeks_Status_EndsAt",
                table: "LeagueWeeks",
                columns: new[] { "Status", "EndsAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EquippedItems");

            migrationBuilder.DropTable(
                name: "LeagueGroupMembers");

            migrationBuilder.DropTable(
                name: "Inventory");

            migrationBuilder.DropTable(
                name: "LeagueGroups");

            migrationBuilder.DropTable(
                name: "Items");

            migrationBuilder.DropTable(
                name: "LeagueWeeks");

            migrationBuilder.AlterColumn<int>(
                name: "BitsEarned",
                table: "MatchPlayers",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(7,1)",
                oldPrecision: 7,
                oldScale: 1);
        }
    }
}
