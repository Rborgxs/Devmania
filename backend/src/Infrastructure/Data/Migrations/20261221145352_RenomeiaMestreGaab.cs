using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenomeiaMestreGaab : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Masters",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "ImageUrl", "Name" },
                values: new object[] { "assets/characters/gaab_default.png", "Gaab" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Masters",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "ImageUrl", "Name" },
                values: new object[] { "assets/characters/gabi_default.png", "Gabi" });
        }
    }
}
