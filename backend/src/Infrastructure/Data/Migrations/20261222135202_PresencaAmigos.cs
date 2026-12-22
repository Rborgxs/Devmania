using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PresencaAmigos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastSeenAt",
                table: "PlayerProfiles",
                type: "datetime(6)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastSeenAt",
                table: "PlayerProfiles");
        }
    }
}
