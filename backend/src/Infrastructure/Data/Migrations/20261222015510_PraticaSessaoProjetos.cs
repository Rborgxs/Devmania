using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class PraticaSessaoProjetos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "AccumulatedMs",
                table: "QuestSessions",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<DateTime>(
                name: "ActiveSince",
                table: "QuestSessions",
                type: "datetime(6)",
                nullable: true);

            // Sessões que já existiam: as abertas continuam correndo desde o início; as resolvidas guardam o tempo final.
            migrationBuilder.Sql(
                "UPDATE `QuestSessions` s SET s.`ActiveSince` = s.`StartedAt` " +
                "WHERE NOT EXISTS (SELECT 1 FROM `QuestCompletions` c WHERE c.`UserId` = s.`UserId` AND c.`QuestId` = s.`QuestId`);");
            migrationBuilder.Sql(
                "UPDATE `QuestSessions` s JOIN `QuestCompletions` c ON c.`UserId` = s.`UserId` AND c.`QuestId` = s.`QuestId` " +
                "SET s.`AccumulatedMs` = c.`DurationMs`;");

            migrationBuilder.AddColumn<string>(
                name: "Module",
                table: "QuestProblemTests",
                type: "varchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "QuestProblemFiles",
                columns: table => new
                {
                    QuestProblemId = table.Column<int>(type: "int", nullable: false),
                    Path = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    Editable = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestProblemFiles", x => new { x.QuestProblemId, x.Path });
                    table.ForeignKey(
                        name: "FK_QuestProblemFiles_QuestProblems_QuestProblemId",
                        column: x => x.QuestProblemId,
                        principalTable: "QuestProblems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "QuestProblemLikes",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    QuestProblemId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestProblemLikes", x => new { x.UserId, x.QuestProblemId });
                    table.ForeignKey(
                        name: "FK_QuestProblemLikes_QuestProblems_QuestProblemId",
                        column: x => x.QuestProblemId,
                        principalTable: "QuestProblems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_QuestProblemLikes_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 101,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 102,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 103,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 104,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 105,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 106,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 201,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 202,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 203,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 204,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 205,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 206,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 301,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 302,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 303,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 304,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 305,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 306,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 401,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 402,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 403,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 404,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 405,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 406,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 501,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 502,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 503,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 504,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 505,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 506,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 601,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 602,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 603,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 604,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 605,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 606,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10101,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10102,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10103,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10104,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10105,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10106,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10201,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10202,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10203,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10204,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10205,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10206,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10301,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10302,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10303,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10304,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10305,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10306,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10401,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10402,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10403,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10404,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10405,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10406,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10501,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10502,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10503,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10504,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10505,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10506,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10601,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10602,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10603,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10604,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10605,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10606,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10701,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10702,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10703,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10704,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10705,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10706,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "TerminalCommands",
                keyColumn: "Id",
                keyValue: 1,
                column: "Response",
                value: "Comandos disponíveis:\n  ajuda               mostra esta lista\n  git status          estado do repositório\n  git add <arquivo>   prepara as alterações (ou \"git add .\")\n  git diff            mostra o que mudou\n  git commit -m \"...\" registra as alterações\n  git log             histórico de commits\n  git push            envia para o repositório remoto\n  git pull            busca alterações do remoto\n  git branch          lista as branches\n  ls                  lista os arquivos da quest\n  cat <arquivo>       mostra um arquivo da quest (o original)\n  pwd                 mostra a pasta atual\n  limpar              limpa o terminal");

            migrationBuilder.InsertData(
                table: "TerminalCommands",
                columns: new[] { "Id", "Command", "MatchPrefix", "Response" },
                values: new object[,]
                {
                    { 11, "git add", true, "" },
                    { 12, "git diff", false, "diff --git a/solucao b/solucao\n--- a/solucao\n+++ b/solucao\n@@ alterações da sua solução @@" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuestSessions_UserId_ActiveSince",
                table: "QuestSessions",
                columns: new[] { "UserId", "ActiveSince" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_QuestSessions_Accumulated",
                table: "QuestSessions",
                sql: "`AccumulatedMs` >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_QuestProblemLikes_QuestProblemId",
                table: "QuestProblemLikes",
                column: "QuestProblemId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuestProblemFiles");

            migrationBuilder.DropTable(
                name: "QuestProblemLikes");

            migrationBuilder.DropIndex(
                name: "IX_QuestSessions_UserId_ActiveSince",
                table: "QuestSessions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_QuestSessions_Accumulated",
                table: "QuestSessions");

            migrationBuilder.DeleteData(
                table: "TerminalCommands",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "TerminalCommands",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DropColumn(
                name: "AccumulatedMs",
                table: "QuestSessions");

            migrationBuilder.DropColumn(
                name: "ActiveSince",
                table: "QuestSessions");

            migrationBuilder.DropColumn(
                name: "Module",
                table: "QuestProblemTests");

            migrationBuilder.UpdateData(
                table: "TerminalCommands",
                keyColumn: "Id",
                keyValue: 1,
                column: "Response",
                value: "Comandos disponíveis:\n  ajuda               mostra esta lista\n  git status          estado do repositório\n  git add .           prepara as alterações\n  git commit -m \"...\" registra as alterações\n  git log             histórico de commits\n  git push            envia para o repositório remoto\n  git pull            busca alterações do remoto\n  git branch          lista as branches\n  ls                  lista os arquivos\n  pwd                 mostra a pasta atual");
        }
    }
}
