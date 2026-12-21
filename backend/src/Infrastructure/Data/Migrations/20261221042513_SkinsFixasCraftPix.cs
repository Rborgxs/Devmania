using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SkinsFixasCraftPix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Items_Price",
                table: "Items");

            migrationBuilder.AddColumn<bool>(
                name: "IsStarter",
                table: "Items",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 11,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 12,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 13,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 16,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 17,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 18,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 19,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 20,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 21,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 22,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 23,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 24,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 25,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 26,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 27,
                columns: new[] { "IsActive", "IsStarter" },
                values: new object[] { false, false });

            migrationBuilder.InsertData(
                table: "Items",
                columns: new[] { "Id", "AssetUrl", "Description", "IsActive", "IsStarter", "LayerOrder", "Name", "PriceGold", "PriceJewel", "Rarity", "Slot", "Type" },
                values: new object[,]
                {
                    { 28, "cavaleiro-1", "O escudeiro do reino, pronto para o primeiro duelo.", true, true, 0, "Cavaleiro", null, null, 1, 7, 1 },
                    { 29, "monstro-1", "Programa melhor depois da meia-noite.", true, true, 0, "Vampiro", null, null, 1, 7, 1 },
                    { 30, "orc-1", "Resolve tudo na força bruta, inclusive os loops.", true, true, 0, "Orc", null, null, 1, 7, 1 },
                    { 31, "cavaleiro-2", "Armadura polida por mil code reviews.", true, false, 0, "Cavaleiro de Prata", 120, null, 3, 7, 1 },
                    { 32, "monstro-2", "Viu nascer e morrer três frameworks.", true, false, 0, "Vampiro Ancião", 120, null, 3, 7, 1 },
                    { 33, "orc-2", "Derruba bugs com um golpe só.", true, false, 0, "Orc Guerreiro", 120, null, 3, 7, 1 },
                    { 34, "cavaleiro-3", "Guarda a branch principal do rei.", true, false, 0, "Cavaleiro Real", null, 12, 4, 7, 1 },
                    { 35, "monstro-3", "Domina a noite e o deploy de sexta.", true, false, 0, "Vampiro Lorde", null, 12, 4, 7, 1 },
                    { 36, "orc-3", "Comanda a horda do refactor.", true, false, 0, "Orc Chefe", null, 12, 4, 7, 1 },
                    { 37, "touro", "Teimoso como um merge conflict.", true, false, 0, "Touro", 120, null, 3, 6, 2 },
                    { 38, "bezerro", "Ainda está aprendendo a andar, como o seu primeiro for.", true, false, 0, "Bezerro", 80, null, 2, 6, 2 },
                    { 39, "pintinho", "Pequeno, mas pia a cada teste que passa.", true, false, 0, "Pintinho", 40, null, 1, 6, 2 },
                    { 40, "cordeiro", "Segue você para qualquer branch.", true, false, 0, "Cordeiro", 60, null, 2, 6, 2 },
                    { 41, "porquinho", "Adora uma lama de código legado.", true, false, 0, "Porquinho", 60, null, 2, 6, 2 },
                    { 42, "galo", "Canta quando o build quebra.", true, false, 0, "Galo", 50, null, 1, 6, 2 },
                    { 43, "ovelha", "Conta linhas de código para dormir.", true, false, 0, "Ovelha", 90, null, 3, 6, 2 },
                    { 44, "peru", "Desconfia de qualquer dezembro.", true, false, 0, "Peru", 70, null, 2, 6, 2 },
                    { 45, "gato", "Nasceu num vaso e nunca mais saiu de perto.", true, false, 0, "Gato", 100, null, 3, 6, 2 }
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Items_Price",
                table: "Items",
                sql: "(`IsStarter` AND `PriceGold` IS NULL AND `PriceJewel` IS NULL) OR (NOT `IsStarter` AND (`PriceGold` IS NULL) <> (`PriceJewel` IS NULL) AND COALESCE(`PriceGold`, `PriceJewel`) > 0)");

            // Contas que já existem ganham os brindes (as skins de nível 1) e o Cavaleiro equipado.
            migrationBuilder.Sql(
                "INSERT IGNORE INTO `Inventory` (`UserId`, `ItemId`, `AcquiredAt`) " +
                "SELECT p.`UserId`, i.`Id`, UTC_TIMESTAMP(6) FROM `PlayerProfiles` p CROSS JOIN `Items` i WHERE i.`IsStarter`;");
            migrationBuilder.Sql(
                "INSERT IGNORE INTO `EquippedItems` (`UserId`, `Slot`, `ItemId`) " +
                "SELECT p.`UserId`, 7, 28 FROM `PlayerProfiles` p;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Items_Price",
                table: "Items");

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 28);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 29);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 30);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 31);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 32);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 33);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 34);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 35);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 36);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 37);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 38);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 39);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 40);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 41);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 42);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 43);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 44);

            migrationBuilder.DeleteData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 45);

            migrationBuilder.DropColumn(
                name: "IsStarter",
                table: "Items");

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 1,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 2,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 3,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 4,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 5,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 6,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 7,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 8,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 9,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 10,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 11,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 12,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 13,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 14,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 15,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 16,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 17,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 18,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 19,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 20,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 21,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 22,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 23,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 24,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 25,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 26,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Items",
                keyColumn: "Id",
                keyValue: 27,
                column: "IsActive",
                value: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Items_Price",
                table: "Items",
                sql: "(`PriceGold` IS NULL) <> (`PriceJewel` IS NULL) AND COALESCE(`PriceGold`, `PriceJewel`) > 0");
        }
    }
}
