using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class MestreEstatisticas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Topic",
                table: "Submissions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TrainingProblemId",
                table: "Submissions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Topic",
                table: "QuestProblems",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "FreeTrainingCredits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    QuestId = table.Column<int>(type: "int", nullable: false),
                    Difficulty = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UsedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    SessionId = table.Column<Guid>(type: "char(36)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FreeTrainingCredits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FreeTrainingCredits_Quests_QuestId",
                        column: x => x.QuestId,
                        principalTable: "Quests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FreeTrainingCredits_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "MentorRecommendations",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Date = table.Column<DateTime>(type: "date", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Topic = table.Column<int>(type: "int", nullable: true),
                    Text = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    Link = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MentorRecommendations", x => new { x.UserId, x.Date, x.Order });
                    table.ForeignKey(
                        name: "FK_MentorRecommendations_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "MentorStates",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    StatsComputedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    LastReminderAt = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MentorStates", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_MentorStates_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PlayerTopicStats",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Topic = table.Column<int>(type: "int", nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    Successes = table.Column<int>(type: "int", nullable: false),
                    AvgDurationMs = table.Column<long>(type: "bigint", nullable: false),
                    LastPracticedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    SyntaxErrors = table.Column<int>(type: "int", nullable: false),
                    RuntimeErrors = table.Column<int>(type: "int", nullable: false),
                    TimeoutErrors = table.Column<int>(type: "int", nullable: false),
                    WrongAnswers = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerTopicStats", x => new { x.UserId, x.Topic });
                    table.CheckConstraint("CK_PlayerTopicStats_Successes", "`Successes` >= 0 AND `Successes` <= `Attempts`");
                    table.ForeignKey(
                        name: "FK_PlayerTopicStats_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.UpdateData(
                table: "QuestProblems",
                keyColumn: "Id",
                keyValue: 1,
                column: "Topic",
                value: 2);

            migrationBuilder.UpdateData(
                table: "QuestProblems",
                keyColumn: "Id",
                keyValue: 2,
                column: "Topic",
                value: 1);

            migrationBuilder.UpdateData(
                table: "QuestProblems",
                keyColumn: "Id",
                keyValue: 3,
                column: "Topic",
                value: 3);

            migrationBuilder.UpdateData(
                table: "QuestProblems",
                keyColumn: "Id",
                keyValue: 4,
                column: "Topic",
                value: 2);

            migrationBuilder.UpdateData(
                table: "QuestProblems",
                keyColumn: "Id",
                keyValue: 5,
                column: "Topic",
                value: 1);

            migrationBuilder.UpdateData(
                table: "QuestProblems",
                keyColumn: "Id",
                keyValue: 6,
                column: "Topic",
                value: 4);

            migrationBuilder.UpdateData(
                table: "QuestProblems",
                keyColumn: "Id",
                keyValue: 101,
                column: "Topic",
                value: 2);

            migrationBuilder.UpdateData(
                table: "QuestProblems",
                keyColumn: "Id",
                keyValue: 102,
                column: "Topic",
                value: 2);

            migrationBuilder.UpdateData(
                table: "QuestProblems",
                keyColumn: "Id",
                keyValue: 103,
                column: "Topic",
                value: 6);

            migrationBuilder.UpdateData(
                table: "QuestProblems",
                keyColumn: "Id",
                keyValue: 104,
                column: "Topic",
                value: 4);

            migrationBuilder.UpdateData(
                table: "QuestProblems",
                keyColumn: "Id",
                keyValue: 105,
                column: "Topic",
                value: 3);

            migrationBuilder.UpdateData(
                table: "QuestProblems",
                keyColumn: "Id",
                keyValue: 106,
                column: "Topic",
                value: 5);

            migrationBuilder.UpdateData(
                table: "QuestProblems",
                keyColumn: "Id",
                keyValue: 107,
                column: "Topic",
                value: 1);

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_Kind_CreatedAt",
                table: "Submissions",
                columns: new[] { "Kind", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FreeTrainingCredits_QuestId",
                table: "FreeTrainingCredits",
                column: "QuestId");

            migrationBuilder.CreateIndex(
                name: "IX_FreeTrainingCredits_UserId_QuestId",
                table: "FreeTrainingCredits",
                columns: new[] { "UserId", "QuestId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FreeTrainingCredits");

            migrationBuilder.DropTable(
                name: "MentorRecommendations");

            migrationBuilder.DropTable(
                name: "MentorStates");

            migrationBuilder.DropTable(
                name: "PlayerTopicStats");

            migrationBuilder.DropIndex(
                name: "IX_Submissions_Kind_CreatedAt",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "Topic",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "TrainingProblemId",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "Topic",
                table: "QuestProblems");
        }
    }
}
