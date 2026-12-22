using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InboxDetalhes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Amount",
                table: "InboxMessages",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Currency",
                table: "InboxMessages",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ItemId",
                table: "InboxMessages",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WeekOutcome",
                table: "InboxMessages",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Amount",
                table: "InboxMessages");

            migrationBuilder.DropColumn(
                name: "Currency",
                table: "InboxMessages");

            migrationBuilder.DropColumn(
                name: "ItemId",
                table: "InboxMessages");

            migrationBuilder.DropColumn(
                name: "WeekOutcome",
                table: "InboxMessages");
        }
    }
}
