using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SolucoesQuest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QuestSolutions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    QuestProblemId = table.Column<int>(type: "int", nullable: false),
                    Language = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "mediumtext", nullable: false),
                    NormalizedHash = table.Column<string>(type: "char(64)", fixedLength: true, maxLength: 64, nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    DurationMs = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestSolutions", x => x.Id);
                    table.CheckConstraint("CK_QuestSolutions_Attempts", "`Attempts` >= 1");
                    table.ForeignKey(
                        name: "FK_QuestSolutions_QuestProblems_QuestProblemId",
                        column: x => x.QuestProblemId,
                        principalTable: "QuestProblems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_QuestSolutions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "SolutionComments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    SolutionId = table.Column<Guid>(type: "char(36)", nullable: false),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Text = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolutionComments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolutionComments_QuestSolutions_SolutionId",
                        column: x => x.SolutionId,
                        principalTable: "QuestSolutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SolutionComments_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "SolutionLikes",
                columns: table => new
                {
                    SolutionId = table.Column<Guid>(type: "char(36)", nullable: false),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolutionLikes", x => new { x.SolutionId, x.UserId });
                    table.ForeignKey(
                        name: "FK_SolutionLikes_QuestSolutions_SolutionId",
                        column: x => x.SolutionId,
                        principalTable: "QuestSolutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SolutionLikes_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_QuestSolutions_QuestProblemId_Language_NormalizedHash",
                table: "QuestSolutions",
                columns: new[] { "QuestProblemId", "Language", "NormalizedHash" });

            migrationBuilder.CreateIndex(
                name: "IX_QuestSolutions_UserId_QuestProblemId_Language",
                table: "QuestSolutions",
                columns: new[] { "UserId", "QuestProblemId", "Language" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolutionComments_SolutionId_Id",
                table: "SolutionComments",
                columns: new[] { "SolutionId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_SolutionComments_UserId",
                table: "SolutionComments",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SolutionLikes_UserId",
                table: "SolutionLikes",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SolutionComments");

            migrationBuilder.DropTable(
                name: "SolutionLikes");

            migrationBuilder.DropTable(
                name: "QuestSolutions");
        }
    }
}
