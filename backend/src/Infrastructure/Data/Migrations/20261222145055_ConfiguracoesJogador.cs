using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ConfiguracoesJogador : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PlayerSettings",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    MentorTips = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true),
                    Invites = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true),
                    Events = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true),
                    PetCare = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerSettings", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_PlayerSettings_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlayerSettings");
        }
    }
}
