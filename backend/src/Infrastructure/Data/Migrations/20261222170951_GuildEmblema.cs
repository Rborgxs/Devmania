using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class GuildEmblema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EmblemColor",
                table: "Guilds",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "azul");

            migrationBuilder.AddColumn<string>(
                name: "EmblemIcon",
                table: "Guilds",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "shield");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmblemColor",
                table: "Guilds");

            migrationBuilder.DropColumn(
                name: "EmblemIcon",
                table: "Guilds");
        }
    }
}
