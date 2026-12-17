using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "EmailVerificationCodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    Email = table.Column<string>(type: "varchar(254)", maxLength: 254, nullable: false),
                    CodeHash = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    ConsumedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmailVerificationCodes", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "GameModes",
                columns: table => new
                {
                    Mode = table.Column<int>(type: "int", nullable: false),
                    BitsMultiplier = table.Column<decimal>(type: "decimal(4,2)", precision: 4, scale: 2, nullable: false),
                    RoundTimeMinutes = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameModes", x => x.Mode);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Masters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false),
                    Title = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false),
                    Description = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    ImageUrl = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: false),
                    Traits = table.Column<string>(type: "longtext", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Masters", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "QuestProblems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Difficulty = table.Column<int>(type: "int", nullable: true),
                    WeeklyLevel = table.Column<int>(type: "int", nullable: true),
                    ReviewStatus = table.Column<int>(type: "int", nullable: false),
                    RulesJson = table.Column<string>(type: "longtext", nullable: false),
                    RestrictionsJson = table.Column<string>(type: "longtext", nullable: false),
                    ExamplesJson = table.Column<string>(type: "longtext", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestProblems", x => x.Id);
                    table.CheckConstraint("CK_QuestProblems_KindShape", "(`Kind` = 1 AND `Difficulty` IS NOT NULL AND `WeeklyLevel` IS NULL) OR (`Kind` = 2 AND `Difficulty` IS NULL AND `WeeklyLevel` IS NOT NULL)");
                    table.CheckConstraint("CK_QuestProblems_WeeklyLevel", "`WeeklyLevel` IS NULL OR (`WeeklyLevel` BETWEEN 1 AND 7)");
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Roles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    Name = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "longtext", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "TerminalCommands",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Command = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    Response = table.Column<string>(type: "text", nullable: false),
                    MatchPrefix = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TerminalCommands", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UserName = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    PasswordHash = table.Column<string>(type: "longtext", nullable: true),
                    SecurityStamp = table.Column<string>(type: "longtext", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "longtext", nullable: true),
                    PhoneNumber = table.Column<string>(type: "longtext", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetime", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "QuestProblemHints",
                columns: table => new
                {
                    QuestProblemId = table.Column<int>(type: "int", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestProblemHints", x => new { x.QuestProblemId, x.Order });
                    table.CheckConstraint("CK_QuestProblemHints_Order", "`Order` BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_QuestProblemHints_QuestProblems_QuestProblemId",
                        column: x => x.QuestProblemId,
                        principalTable: "QuestProblems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "QuestProblemStarters",
                columns: table => new
                {
                    QuestProblemId = table.Column<int>(type: "int", nullable: false),
                    Language = table.Column<int>(type: "int", nullable: false),
                    FunctionName = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false),
                    StarterCode = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestProblemStarters", x => new { x.QuestProblemId, x.Language });
                    table.ForeignKey(
                        name: "FK_QuestProblemStarters_QuestProblems_QuestProblemId",
                        column: x => x.QuestProblemId,
                        principalTable: "QuestProblems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "QuestProblemTests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    QuestProblemId = table.Column<int>(type: "int", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    InputJson = table.Column<string>(type: "text", nullable: false),
                    ExpectedJson = table.Column<string>(type: "text", nullable: false),
                    Hidden = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestProblemTests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuestProblemTests_QuestProblems_QuestProblemId",
                        column: x => x.QuestProblemId,
                        principalTable: "QuestProblems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Quests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateTime>(type: "date", nullable: false),
                    Difficulty = table.Column<int>(type: "int", nullable: true),
                    DayLevel = table.Column<int>(type: "int", nullable: true),
                    Slot = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    QuestProblemId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Quests", x => x.Id);
                    table.CheckConstraint("CK_Quests_DayLevel", "`DayLevel` IS NULL OR (`DayLevel` BETWEEN 1 AND 7)");
                    table.CheckConstraint("CK_Quests_Slot", "`Slot` BETWEEN 0 AND 3");
                    table.ForeignKey(
                        name: "FK_Quests_QuestProblems_QuestProblemId",
                        column: x => x.QuestProblemId,
                        principalTable: "QuestProblems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "RoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    RoleId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ClaimType = table.Column<string>(type: "longtext", nullable: true),
                    ClaimValue = table.Column<string>(type: "longtext", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RoleClaims_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "LedgerEntries",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Currency = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<int>(type: "int", nullable: false),
                    RefType = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: true),
                    RefId = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: true),
                    BalanceAfter = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LedgerEntries", x => x.Id);
                    table.CheckConstraint("CK_LedgerEntries_Amount", "`Amount` <> 0");
                    table.CheckConstraint("CK_LedgerEntries_BalanceAfter", "`BalanceAfter` >= 0");
                    table.ForeignKey(
                        name: "FK_LedgerEntries_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PlayerLeagues",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    League = table.Column<int>(type: "int", nullable: true),
                    Division = table.Column<int>(type: "int", nullable: true),
                    PlacementDone = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerLeagues", x => x.UserId);
                    table.CheckConstraint("CK_PlayerLeagues_Division", "`Division` IS NULL OR (`Division` BETWEEN 1 AND 4)");
                    table.ForeignKey(
                        name: "FK_PlayerLeagues_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PlayerModeRatings",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Mode = table.Column<int>(type: "int", nullable: false),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    MatchesPlayed = table.Column<int>(type: "int", nullable: false),
                    LastPlayedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    InactivityBoostLeft = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerModeRatings", x => new { x.UserId, x.Mode });
                    table.CheckConstraint("CK_PlayerModeRatings_Rating", "`Rating` >= 0");
                    table.ForeignKey(
                        name: "FK_PlayerModeRatings_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "PlayerProfiles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    DisplayName = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    Bio = table.Column<string>(type: "varchar(280)", maxLength: 280, nullable: true),
                    MasterId = table.Column<int>(type: "int", nullable: true),
                    PreferredLanguage = table.Column<int>(type: "int", nullable: false),
                    GoldBalance = table.Column<int>(type: "int", nullable: false),
                    JewelBalance = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerProfiles", x => x.UserId);
                    table.CheckConstraint("CK_PlayerProfiles_GoldBalance", "`GoldBalance` >= 0");
                    table.CheckConstraint("CK_PlayerProfiles_JewelBalance", "`JewelBalance` >= 0");
                    table.ForeignKey(
                        name: "FK_PlayerProfiles_Masters_MasterId",
                        column: x => x.MasterId,
                        principalTable: "Masters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_PlayerProfiles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "UserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ClaimType = table.Column<string>(type: "longtext", nullable: true),
                    ClaimValue = table.Column<string>(type: "longtext", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserClaims_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "UserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "varchar(255)", nullable: false),
                    ProviderKey = table.Column<string>(type: "varchar(255)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "longtext", nullable: true),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_UserLogins_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "UserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    RoleId = table.Column<Guid>(type: "char(36)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_UserRoles_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserRoles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "UserTokens",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    LoginProvider = table.Column<string>(type: "varchar(255)", nullable: false),
                    Name = table.Column<string>(type: "varchar(255)", nullable: false),
                    Value = table.Column<string>(type: "longtext", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_UserTokens_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "QuestCompletions",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    QuestId = table.Column<int>(type: "int", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    DurationMs = table.Column<long>(type: "bigint", nullable: false),
                    HintsUsed = table.Column<int>(type: "int", nullable: false),
                    GoldEarned = table.Column<int>(type: "int", nullable: false),
                    FreeTrainingGranted = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestCompletions", x => new { x.UserId, x.QuestId });
                    table.CheckConstraint("CK_QuestCompletions_HintsUsed", "`HintsUsed` BETWEEN 0 AND 3");
                    table.ForeignKey(
                        name: "FK_QuestCompletions_Quests_QuestId",
                        column: x => x.QuestId,
                        principalTable: "Quests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QuestCompletions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "QuestHintUnlocks",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    QuestId = table.Column<int>(type: "int", nullable: false),
                    HintOrder = table.Column<int>(type: "int", nullable: false),
                    PricePaid = table.Column<int>(type: "int", nullable: false),
                    UnlockedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestHintUnlocks", x => new { x.UserId, x.QuestId, x.HintOrder });
                    table.CheckConstraint("CK_QuestHintUnlocks_HintOrder", "`HintOrder` BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_QuestHintUnlocks_Quests_QuestId",
                        column: x => x.QuestId,
                        principalTable: "Quests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_QuestHintUnlocks_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "QuestSessions",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    QuestId = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestSessions", x => new { x.UserId, x.QuestId });
                    table.ForeignKey(
                        name: "FK_QuestSessions_Quests_QuestId",
                        column: x => x.QuestId,
                        principalTable: "Quests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_QuestSessions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Submissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    QuestId = table.Column<int>(type: "int", nullable: true),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "mediumtext", nullable: false),
                    Language = table.Column<int>(type: "int", nullable: false),
                    PassedTests = table.Column<int>(type: "int", nullable: false),
                    TotalTests = table.Column<int>(type: "int", nullable: false),
                    ErrorType = table.Column<int>(type: "int", nullable: false),
                    DurationMs = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Submissions", x => x.Id);
                    table.CheckConstraint("CK_Submissions_Tests", "`PassedTests` >= 0 AND `PassedTests` <= `TotalTests`");
                    table.ForeignKey(
                        name: "FK_Submissions_Quests_QuestId",
                        column: x => x.QuestId,
                        principalTable: "Quests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Submissions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.InsertData(
                table: "GameModes",
                columns: new[] { "Mode", "BitsMultiplier", "RoundTimeMinutes" },
                values: new object[,]
                {
                    { 1, 1.0m, 10 },
                    { 2, 1.2m, 10 },
                    { 3, 1.1m, null }
                });

            migrationBuilder.InsertData(
                table: "Masters",
                columns: new[] { "Id", "Description", "ImageUrl", "Name", "Title", "Traits" },
                values: new object[,]
                {
                    { 1, "Um jovem hábil e veloz em eliminar bugs e frio em suas execuções.", "assets/characters/caua_default.png", "Cauã", "Ninja", "[{\"icon\":\"\",\"label\":\"Calmo\"},{\"icon\":\"\",\"label\":\"Direto\"},{\"icon\":\"\",\"label\":\"Detalhista\"}]" },
                    { 2, "Possui um vasto conhecimento em codificação e costuma frequentar lugares públicos para falar sobre imersões.", "assets/characters/gabi_default.png", "Gabi", "Mago", "[{\"icon\":\"\",\"label\":\"Prestativo\"},{\"icon\":\"\",\"label\":\"Apoiador\"},{\"icon\":\"\",\"label\":\"Simp\\u00E1tico\"}]" },
                    { 3, "Não se engane. O que ela tem de tamanho, ela tem de poder. Não a irrite!", "assets/characters/kelly_default.png", "Kelly", "Valquíria", "[{\"icon\":\"\",\"label\":\"Otimista\"},{\"icon\":\"\",\"label\":\"Divertida\"},{\"icon\":\"\",\"label\":\"Ombro-amigo\"}]" },
                    { 4, "Mente fria, coração quente... Esse cara sabe como encarar erros de código sem dar um chute no PC.", "assets/characters/luiz_default.png", "Luiz", "Monge", "[{\"icon\":\"\",\"label\":\"Calmo\"},{\"icon\":\"\",\"label\":\"Investigativo\"},{\"icon\":\"\",\"label\":\"Criativo\"}]" },
                    { 5, "Tão dócil! Tem uma ótima precisão nos códigos e um bom papo caso queira conversar do seu projeto.", "assets/characters/marcelle_default.png", "Marcelle", "Arqueira", "[{\"icon\":\"\",\"label\":\"Ombro-amigo\"},{\"icon\":\"\",\"label\":\"Otimista\"},{\"icon\":\"\",\"label\":\"Empolgada\"}]" },
                    { 6, "Um grande mestre que já guiou vários grandes aventureiros em suas jornadas. Pode ser a sua vez!", "assets/characters/marcelo_default.png", "Marcelo", "Elfo Mágico", "[{\"icon\":\"\",\"label\":\"S\\u00E9rio\"},{\"icon\":\"\",\"label\":\"Prestativo\"},{\"icon\":\"\",\"label\":\"Investigativo\"}]" },
                    { 7, "\"A seu serviço!\", com certeza será um companheiro leal em sua jornada.", "assets/characters/ronald_default.png", "Ronald", "Cavaleiro Real", "[{\"icon\":\"\",\"label\":\"Divertido\"},{\"icon\":\"\",\"label\":\"Simp\\u00E1tico\"},{\"icon\":\"\",\"label\":\"Otimista\"}]" },
                    { 8, "Durante muitos anos viajou por vastas terras, possuiu muitos reinos, travou muitas batalhas e adquiriu o nome \"Tchan\" como nome de guerra.", "assets/characters/tchan_default.png", "Tchan", "Bárbaro", "[{\"icon\":\"\",\"label\":\"Divertido\"},{\"icon\":\"\",\"label\":\"Apoiador\"},{\"icon\":\"\",\"label\":\"Empolgado\"}]" }
                });

            migrationBuilder.InsertData(
                table: "QuestProblems",
                columns: new[] { "Id", "Description", "Difficulty", "ExamplesJson", "Kind", "RestrictionsJson", "ReviewStatus", "RulesJson", "Title", "WeeklyLevel" },
                values: new object[,]
                {
                    { 1, "O Rei precisa enviar mensagens urgentes ao reino. Crie uma função que formate nomes para os pergaminhos reais, capitalizando cada parte do nome e do sobrenome.", 1, "[{\"input\":\"formatName(\\u0022arthur\\u0022, \\u0022pendragon\\u0022)\",\"output\":\"\\u0022Arthur Pendragon\\u0022\",\"explanation\":null},{\"input\":\"formatName(\\u0022lancelot\\u0022, \\u0022du lac\\u0022)\",\"output\":\"\\u0022Lancelot Du Lac\\u0022\",\"explanation\":\"Cada parte do sobrenome tamb\\u00E9m \\u00E9 capitalizada.\"}]", 1, "[\"1 \\u003C= firstName.length \\u003C= 50\",\"1 \\u003C= lastName.length \\u003C= 50\",\"As partes de um nome s\\u00E3o separadas por um \\u00FAnico espa\\u00E7o.\"]", 1, "[\"Cada parte do nome come\\u00E7a com letra mai\\u00FAscula e o resto fica em min\\u00FAsculas.\",\"Nome e sobrenome s\\u00E3o unidos por um espa\\u00E7o.\"]", "O Mensageiro do Rei", null },
                    { 2, "O tesoureiro do castelo anotou moedas boas e dívidas na mesma lista. Some apenas as moedas válidas, isto é, os valores maiores que zero.", 1, "[{\"input\":\"sumValidCoins([5, -2, 10, 0, 3])\",\"output\":\"18\",\"explanation\":null},{\"input\":\"sumValidCoins([])\",\"output\":\"0\",\"explanation\":null}]", 1, "[\"0 \\u003C= coins.length \\u003C= 1000\",\"-1000 \\u003C= coins[i] \\u003C= 1000\"]", 1, "[\"Valores negativos e zero n\\u00E3o entram na soma.\",\"Lista vazia tem total zero.\"]", "Contagem do Tesouro", null },
                    { 3, "Um feitiço só se ativa quando uma runa aparece pela segunda vez. Dada a sequência de runas, retorne a primeira runa a se repetir, ou nulo se nenhuma se repetir.", 2, "[{\"input\":\"firstRepeated([\\u0022fogo\\u0022, \\u0022agua\\u0022, \\u0022terra\\u0022, \\u0022agua\\u0022, \\u0022fogo\\u0022])\",\"output\":\"\\u0022agua\\u0022\",\"explanation\":\"\\u0022agua\\u0022 se repete na posi\\u00E7\\u00E3o 3, antes de \\u0022fogo\\u0022 se repetir na posi\\u00E7\\u00E3o 4.\"},{\"input\":\"firstRepeated([\\u0022luz\\u0022, \\u0022sombra\\u0022])\",\"output\":\"null\",\"explanation\":null}]", 1, "[\"0 \\u003C= runes.length \\u003C= 10000\",\"Cada runa \\u00E9 uma palavra em min\\u00FAsculas.\"]", 1, "[\"Vale a runa cuja segunda apari\\u00E7\\u00E3o vem primeiro na sequ\\u00EAncia.\",\"Se nenhuma runa se repete, retorne null (None em Python).\"]", "Runas Repetidas", null },
                    { 4, "Os magos acreditam que frases que se leem igual nos dois sentidos guardam poder. Verifique se um texto é palíndromo, ignorando maiúsculas, espaços e pontuação.", 2, "[{\"input\":\"isPalindrome(\\u0022Socorram-me, subi no onibus em Marrocos\\u0022)\",\"output\":\"true\",\"explanation\":null},{\"input\":\"isPalindrome(\\u0022Excalibur\\u0022)\",\"output\":\"false\",\"explanation\":null}]", 1, "[\"0 \\u003C= text.length \\u003C= 10000\",\"O texto n\\u00E3o tem acentos.\"]", 1, "[\"Considere apenas letras e n\\u00FAmeros.\",\"Mai\\u00FAsculas e min\\u00FAsculas s\\u00E3o iguais.\",\"Texto vazio \\u00E9 pal\\u00EDndromo.\"]", "Palíndromo Arcano", null },
                    { 5, "O capitão da guarda recebeu os turnos de patrulha como pares [início, fim], fora de ordem e às vezes sobrepostos. Junte os turnos que se sobrepõem e retorne os blocos ordenados pelo início.", 3, "[{\"input\":\"mergeShifts([[1, 3], [2, 6], [8, 10], [15, 18]])\",\"output\":\"[[1, 6], [8, 10], [15, 18]]\",\"explanation\":\"[1, 3] e [2, 6] se sobrep\\u00F5em e viram [1, 6].\"},{\"input\":\"mergeShifts([[1, 4], [4, 5]])\",\"output\":\"[[1, 5]]\",\"explanation\":null}]", 1, "[\"0 \\u003C= shifts.length \\u003C= 10000\",\"shifts[i] = [inicio, fim], com inicio \\u003C= fim\"]", 1, "[\"Turnos que se sobrep\\u00F5em viram um s\\u00F3 bloco.\",\"Turnos que se tocam (um termina quando o outro come\\u00E7a) tamb\\u00E9m se juntam.\",\"O resultado vem ordenado pelo in\\u00EDcio.\"]", "A Guarda Noturna", null },
                    { 6, "O cavaleiro precisa atravessar o labirinto do castelo, do canto superior esquerdo ao canto inferior direito. Cada linha da grade é um texto: '.' é chão livre e '#' é parede. Retorne o menor número de passos, andando para cima, baixo, esquerda ou direita, ou -1 se não houver caminho.", 3, "[{\"input\":\"shortestPath([\\u0022..#\\u0022, \\u0022#..\\u0022, \\u0022...\\u0022])\",\"output\":\"4\",\"explanation\":null},{\"input\":\"shortestPath([\\u0022.#\\u0022, \\u0022#.\\u0022])\",\"output\":\"-1\",\"explanation\":null}]", 1, "[\"1 \\u003C= grid.length \\u003C= 100\",\"1 \\u003C= grid[i].length \\u003C= 100\",\"Todas as linhas t\\u00EAm o mesmo tamanho.\"]", 1, "[\"Cada passo move uma casa na horizontal ou na vertical.\",\"N\\u00E3o d\\u00E1 para atravessar paredes nem sair da grade.\",\"Se o in\\u00EDcio ou o fim for parede, n\\u00E3o h\\u00E1 caminho.\"]", "O Caminho do Cavaleiro", null },
                    { 101, "O escriba precisa saber quantas vogais há em cada proclamação. Conte as vogais (a, e, i, o, u) do texto, sem diferenciar maiúsculas de minúsculas.", null, "[{\"input\":\"countVowels(\\u0022Excalibur\\u0022)\",\"output\":\"4\",\"explanation\":null},{\"input\":\"countVowels(\\u0022RITMO\\u0022)\",\"output\":\"2\",\"explanation\":null}]", 2, "[\"0 \\u003C= text.length \\u003C= 10000\",\"O texto n\\u00E3o tem acentos.\"]", 1, "[\"Vogais s\\u00E3o a, e, i, o, u, mai\\u00FAsculas ou min\\u00FAsculas.\",\"Outros caracteres n\\u00E3o contam.\"]", "Contagem de Vogais", 1 },
                    { 102, "Um pergaminho foi copiado de trás para a frente. Inverta a ordem das palavras da frase, removendo espaços extras.", null, "[{\"input\":\"reverseWords(\\u0022o rei chegou\\u0022)\",\"output\":\"\\u0022chegou rei o\\u0022\",\"explanation\":null},{\"input\":\"reverseWords(\\u0022  espada   de   prata \\u0022)\",\"output\":\"\\u0022prata de espada\\u0022\",\"explanation\":null}]", 2, "[\"0 \\u003C= sentence.length \\u003C= 10000\"]", 1, "[\"Palavras s\\u00E3o separadas por um ou mais espa\\u00E7os.\",\"O resultado tem as palavras em ordem inversa, separadas por um \\u00FAnico espa\\u00E7o, sem espa\\u00E7os nas pontas.\"]", "Pergaminho Invertido", 2 },
                    { 103, "O alquimista reduz cada número somando seus dígitos até sobrar um só dígito. Retorne esse dígito final, chamado raiz digital.", null, "[{\"input\":\"digitalRoot(9875)\",\"output\":\"2\",\"explanation\":\"9 \\u002B 8 \\u002B 7 \\u002B 5 = 29, 2 \\u002B 9 = 11, 1 \\u002B 1 = 2.\"},{\"input\":\"digitalRoot(38)\",\"output\":\"2\",\"explanation\":null}]", 2, "[\"0 \\u003C= n \\u003C= 2000000000\"]", 1, "[\"Some os d\\u00EDgitos do n\\u00FAmero; se o resultado tiver mais de um d\\u00EDgito, repita.\",\"A raiz digital de 0 \\u00E9 0.\"]", "Raiz Mágica", 3 },
                    { 104, "Os selos mágicos só funcionam se cada abertura tiver o fechamento certo. Verifique se os parênteses (), colchetes [] e chaves {} do texto estão equilibrados e bem aninhados.", null, "[{\"input\":\"isBalanced(\\u0022(a[b]{c})\\u0022)\",\"output\":\"true\",\"explanation\":null},{\"input\":\"isBalanced(\\u0022([)]\\u0022)\",\"output\":\"false\",\"explanation\":null}]", 2, "[\"0 \\u003C= text.length \\u003C= 10000\"]", 1, "[\"Cada s\\u00EDmbolo de abertura precisa de um fechamento do mesmo tipo.\",\"Os pares n\\u00E3o podem se cruzar: \\u0022([)]\\u0022 n\\u00E3o vale.\",\"Outros caracteres s\\u00E3o ignorados.\"]", "Selos Equilibrados", 4 },
                    { 105, "O bardo quer saber quais palavras mais repete nas suas canções. Retorne as k palavras mais frequentes do texto, da mais frequente para a menos frequente.", null, "[{\"input\":\"topWords(\\u0022o dragao e o cavaleiro e o rei\\u0022, 2)\",\"output\":\"[\\u0022o\\u0022, \\u0022e\\u0022]\",\"explanation\":null},{\"input\":\"topWords(\\u0022beta alfa beta alfa gama\\u0022, 2)\",\"output\":\"[\\u0022alfa\\u0022, \\u0022beta\\u0022]\",\"explanation\":\"Empate em 2: vem primeiro a ordem alfab\\u00E9tica.\"}]", 2, "[\"0 \\u003C= text.length \\u003C= 10000\",\"1 \\u003C= k \\u003C= 100\",\"O texto n\\u00E3o tem acentos.\"]", 1, "[\"Palavras s\\u00E3o sequ\\u00EAncias de letras de a a z; qualquer outro caractere separa palavras.\",\"Mai\\u00FAsculas e min\\u00FAsculas s\\u00E3o a mesma palavra, e o resultado vem em min\\u00FAsculas.\",\"Em empate de frequ\\u00EAncia, a ordem \\u00E9 alfab\\u00E9tica.\",\"Se houver menos de k palavras diferentes, retorne todas.\"]", "Palavras do Bardo", 5 },
                    { 106, "O mercador quer dar o troco com o menor número de moedas. Dados os valores de moeda disponíveis (quantidade ilimitada de cada) e o valor do troco, retorne o menor número de moedas, ou -1 se não for possível.", null, "[{\"input\":\"minCoins([1, 2, 5], 11)\",\"output\":\"3\",\"explanation\":\"5 \\u002B 5 \\u002B 1.\"},{\"input\":\"minCoins([2], 3)\",\"output\":\"-1\",\"explanation\":null}]", 2, "[\"1 \\u003C= coins.length \\u003C= 12\",\"1 \\u003C= coins[i] \\u003C= 10000\",\"0 \\u003C= amount \\u003C= 10000\"]", 1, "[\"Cada valor de moeda pode ser usado quantas vezes quiser.\",\"Troco 0 usa 0 moedas.\",\"Se nenhuma combina\\u00E7\\u00E3o fecha o valor, retorne -1.\"]", "Moedas do Mercador", 6 },
                    { 107, "Depois da tempestade, a água ficou presa entre as torres da muralha. Dada a altura de cada torre (largura 1), calcule quantas unidades de água ficaram acumuladas.", null, "[{\"input\":\"trapWater([0, 1, 0, 2, 1, 0, 1, 3, 2, 1, 2, 1])\",\"output\":\"6\",\"explanation\":null},{\"input\":\"trapWater([4, 2, 0, 3, 2, 5])\",\"output\":\"9\",\"explanation\":null}]", 2, "[\"0 \\u003C= heights.length \\u003C= 20000\",\"0 \\u003C= heights[i] \\u003C= 100000\"]", 1, "[\"A \\u00E1gua sobre uma torre sobe at\\u00E9 a menor entre a torre mais alta \\u00E0 esquerda e a mais alta \\u00E0 direita.\",\"N\\u00E3o acumula \\u00E1gua nas pontas.\"]", "A Muralha e a Chuva", 7 }
                });

            migrationBuilder.InsertData(
                table: "TerminalCommands",
                columns: new[] { "Id", "Command", "MatchPrefix", "Response" },
                values: new object[,]
                {
                    { 1, "ajuda", false, "Comandos disponíveis:\n  ajuda               mostra esta lista\n  git status          estado do repositório\n  git add .           prepara as alterações\n  git commit -m \"...\" registra as alterações\n  git log             histórico de commits\n  git push            envia para o repositório remoto\n  git pull            busca alterações do remoto\n  git branch          lista as branches\n  ls                  lista os arquivos\n  pwd                 mostra a pasta atual" },
                    { 2, "git status", false, "On branch main\nYour branch is up to date with 'origin/main'.\n\nnothing to commit, working tree clean" },
                    { 3, "git add .", false, "" },
                    { 4, "git commit -m", true, "[main a1b2c3d] commit registrado\n 1 file changed" },
                    { 5, "git log", false, "commit a1b2c3d (HEAD -> main, origin/main)\nAuthor: aventureiro <aventureiro@devmania.dev>\n\n    feat: primeira solução" },
                    { 6, "git push", false, "Enumerating objects: 3, done.\nWriting objects: 100% (3/3), done.\nTo origin\n   9f8e7d6..a1b2c3d  main -> main" },
                    { 7, "git pull", false, "Already up to date." },
                    { 8, "git branch", false, "* main" },
                    { 9, "ls", false, "README.md  solucao" },
                    { 10, "pwd", false, "/home/aventureiro/quest" }
                });

            migrationBuilder.InsertData(
                table: "QuestProblemHints",
                columns: new[] { "Order", "QuestProblemId", "Text" },
                values: new object[,]
                {
                    { 1, 1, "Separe cada nome em partes pelo espaço e trate uma parte de cada vez." },
                    { 2, 1, "Em cada parte, deixe a primeira letra maiúscula e o resto minúsculo (em Python, capitalize() faz isso)." },
                    { 3, 1, "Junte as partes de volta com espaço e, no fim, una nome e sobrenome com um espaço entre eles." },
                    { 1, 2, "Comece com um total igual a zero." },
                    { 2, 2, "Percorra as moedas e some só os valores maiores que zero." },
                    { 3, 2, "Lista vazia não precisa de caso especial: o laço não roda e o total continua zero." },
                    { 1, 3, "Guarde as runas que você já viu enquanto percorre a lista." },
                    { 2, 3, "Um Set (JavaScript), set (Python) ou HashSet (C#) responde rápido se a runa já foi vista." },
                    { 3, 3, "Na primeira runa que já estiver guardada, retorne-a. Se a lista acabar, retorne null/None." },
                    { 1, 4, "Primeiro limpe o texto: deixe só letras e números, tudo em minúsculas." },
                    { 2, 4, "Uma expressão regular como [^a-z0-9] (aplicada depois de passar para minúsculas) ajuda na limpeza." },
                    { 3, 4, "Compare o texto limpo com ele mesmo invertido, ou use dois índices vindo das pontas para o meio." },
                    { 1, 5, "Ordene os turnos pelo horário de início." },
                    { 2, 5, "Percorra em ordem: se o turno começa antes ou exatamente no fim do último bloco, estenda o fim desse bloco." },
                    { 3, 5, "Senão, o turno abre um bloco novo. Lembre de usar o maior fim ao estender: um turno pode estar todo dentro de outro." },
                    { 1, 6, "Pense na grade como um grafo: cada casa livre se liga às vizinhas de cima, baixo, esquerda e direita." },
                    { 2, 6, "Uma busca em largura (BFS) com fila encontra o menor número de passos." },
                    { 3, 6, "Marque as casas visitadas para não andar em círculos, e confira antes se o início e o fim estão livres." },
                    { 1, 101, "Passe o texto para minúsculas antes de contar." },
                    { 2, 101, "Percorra letra por letra e verifique se ela está em \"aeiou\"." },
                    { 3, 101, "Some 1 ao contador a cada vogal encontrada." },
                    { 1, 102, "Divida a frase em palavras, descartando os pedaços vazios." },
                    { 2, 102, "Inverta a lista de palavras." },
                    { 3, 102, "Junte as palavras com um único espaço." },
                    { 1, 103, "Para pegar o último dígito use n % 10; para tirá-lo, divida por 10 (parte inteira)." },
                    { 2, 103, "Repita a soma dos dígitos enquanto o número for maior ou igual a 10." },
                    { 3, 103, "Curiosidade: para n > 0, o resultado é 1 + (n - 1) % 9." },
                    { 1, 104, "Use uma pilha: empilhe cada símbolo de abertura." },
                    { 2, 104, "Ao achar um fechamento, o topo da pilha precisa ser a abertura correspondente; se não for, está desequilibrado." },
                    { 3, 104, "No fim, a pilha precisa estar vazia." },
                    { 1, 105, "Passe o texto para minúsculas e separe as palavras por tudo que não for letra." },
                    { 2, 105, "Conte as ocorrências num dicionário (Map, dict ou Dictionary)." },
                    { 3, 105, "Ordene por frequência decrescente e, no empate, alfabeticamente; depois pegue as k primeiras." },
                    { 1, 106, "Escolher sempre a maior moeda nem sempre funciona: com [1, 3, 4] e troco 6, o guloso usa 3 moedas e o certo são 2." },
                    { 2, 106, "Programação dinâmica: calcule o mínimo de moedas para cada valor de 0 até o troco." },
                    { 3, 106, "minimo[v] = 1 + menor minimo[v - moeda] entre as moedas que cabem em v; valores impossíveis ficam marcados como infinito." },
                    { 1, 107, "Para cada torre, a água sobre ela é min(maiorÀEsquerda, maiorÀDireita) - altura, se for positiva." },
                    { 2, 107, "Pré-calcule os máximos da esquerda e da direita em dois vetores, para não recalcular a cada torre." },
                    { 3, 107, "Dá para fazer em uma passada com dois ponteiros, um em cada ponta, avançando sempre pelo lado mais baixo." }
                });

            migrationBuilder.InsertData(
                table: "QuestProblemStarters",
                columns: new[] { "Language", "QuestProblemId", "FunctionName", "StarterCode" },
                values: new object[,]
                {
                    { 1, 1, "formatName", "function formatName(firstName, lastName) {\n  // Capitalize cada parte do nome e do sobrenome.\n  return '';\n}\n" },
                    { 2, 1, "format_name", "def format_name(first_name, last_name):\n    # Capitalize cada parte do nome e do sobrenome.\n    return \"\"\n" },
                    { 3, 1, "FormatName", "using System;\n\npublic class Solution\n{\n    public static string FormatName(string firstName, string lastName)\n    {\n        // Capitalize cada parte do nome e do sobrenome.\n        return \"\";\n    }\n}\n" },
                    { 1, 2, "sumValidCoins", "function sumValidCoins(coins) {\n  // Some apenas os valores maiores que zero.\n  return 0;\n}\n" },
                    { 2, 2, "sum_valid_coins", "def sum_valid_coins(coins):\n    # Some apenas os valores maiores que zero.\n    return 0\n" },
                    { 3, 2, "SumValidCoins", "using System;\n\npublic class Solution\n{\n    public static int SumValidCoins(int[] coins)\n    {\n        // Some apenas os valores maiores que zero.\n        return 0;\n    }\n}\n" },
                    { 1, 3, "firstRepeated", "function firstRepeated(runes) {\n  // Retorne a primeira runa a se repetir, ou null.\n  return null;\n}\n" },
                    { 2, 3, "first_repeated", "def first_repeated(runes):\n    # Retorne a primeira runa a se repetir, ou None.\n    return None\n" },
                    { 3, 3, "FirstRepeated", "using System;\nusing System.Collections.Generic;\n\npublic class Solution\n{\n    public static string FirstRepeated(string[] runes)\n    {\n        // Retorne a primeira runa a se repetir, ou null.\n        return null;\n    }\n}\n" },
                    { 1, 4, "isPalindrome", "function isPalindrome(text) {\n  // Ignore maiúsculas, espaços e pontuação.\n  return false;\n}\n" },
                    { 2, 4, "is_palindrome", "def is_palindrome(text):\n    # Ignore maiúsculas, espaços e pontuação.\n    return False\n" },
                    { 3, 4, "IsPalindrome", "using System;\n\npublic class Solution\n{\n    public static bool IsPalindrome(string text)\n    {\n        // Ignore maiúsculas, espaços e pontuação.\n        return false;\n    }\n}\n" },
                    { 1, 5, "mergeShifts", "function mergeShifts(shifts) {\n  // Junte os turnos sobrepostos e ordene pelo início.\n  return [];\n}\n" },
                    { 2, 5, "merge_shifts", "def merge_shifts(shifts):\n    # Junte os turnos sobrepostos e ordene pelo início.\n    return []\n" },
                    { 3, 5, "MergeShifts", "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\npublic class Solution\n{\n    public static int[][] MergeShifts(int[][] shifts)\n    {\n        // Junte os turnos sobrepostos e ordene pelo início.\n        return new int[0][];\n    }\n}\n" },
                    { 1, 6, "shortestPath", "function shortestPath(grid) {\n  // Retorne o menor número de passos ou -1.\n  return -1;\n}\n" },
                    { 2, 6, "shortest_path", "def shortest_path(grid):\n    # Retorne o menor número de passos ou -1.\n    return -1\n" },
                    { 3, 6, "ShortestPath", "using System;\nusing System.Collections.Generic;\n\npublic class Solution\n{\n    public static int ShortestPath(string[] grid)\n    {\n        // Retorne o menor número de passos ou -1.\n        return -1;\n    }\n}\n" },
                    { 1, 101, "countVowels", "function countVowels(text) {\n  // Conte a, e, i, o, u sem diferenciar maiúsculas.\n  return 0;\n}\n" },
                    { 2, 101, "count_vowels", "def count_vowels(text):\n    # Conte a, e, i, o, u sem diferenciar maiúsculas.\n    return 0\n" },
                    { 3, 101, "CountVowels", "using System;\n\npublic class Solution\n{\n    public static int CountVowels(string text)\n    {\n        // Conte a, e, i, o, u sem diferenciar maiúsculas.\n        return 0;\n    }\n}\n" },
                    { 1, 102, "reverseWords", "function reverseWords(sentence) {\n  // Inverta a ordem das palavras.\n  return '';\n}\n" },
                    { 2, 102, "reverse_words", "def reverse_words(sentence):\n    # Inverta a ordem das palavras.\n    return \"\"\n" },
                    { 3, 102, "ReverseWords", "using System;\nusing System.Linq;\n\npublic class Solution\n{\n    public static string ReverseWords(string sentence)\n    {\n        // Inverta a ordem das palavras.\n        return \"\";\n    }\n}\n" },
                    { 1, 103, "digitalRoot", "function digitalRoot(n) {\n  // Some os dígitos até sobrar um só.\n  return 0;\n}\n" },
                    { 2, 103, "digital_root", "def digital_root(n):\n    # Some os dígitos até sobrar um só.\n    return 0\n" },
                    { 3, 103, "DigitalRoot", "using System;\n\npublic class Solution\n{\n    public static int DigitalRoot(int n)\n    {\n        // Some os dígitos até sobrar um só.\n        return 0;\n    }\n}\n" },
                    { 1, 104, "isBalanced", "function isBalanced(text) {\n  // Verifique (), [] e {}.\n  return false;\n}\n" },
                    { 2, 104, "is_balanced", "def is_balanced(text):\n    # Verifique (), [] e {}.\n    return False\n" },
                    { 3, 104, "IsBalanced", "using System;\nusing System.Collections.Generic;\n\npublic class Solution\n{\n    public static bool IsBalanced(string text)\n    {\n        // Verifique (), [] e {}.\n        return false;\n    }\n}\n" },
                    { 1, 105, "topWords", "function topWords(text, k) {\n  // Retorne as k palavras mais frequentes.\n  return [];\n}\n" },
                    { 2, 105, "top_words", "def top_words(text, k):\n    # Retorne as k palavras mais frequentes.\n    return []\n" },
                    { 3, 105, "TopWords", "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\npublic class Solution\n{\n    public static string[] TopWords(string text, int k)\n    {\n        // Retorne as k palavras mais frequentes.\n        return new string[0];\n    }\n}\n" },
                    { 1, 106, "minCoins", "function minCoins(coins, amount) {\n  // Menor número de moedas para o troco, ou -1.\n  return -1;\n}\n" },
                    { 2, 106, "min_coins", "def min_coins(coins, amount):\n    # Menor número de moedas para o troco, ou -1.\n    return -1\n" },
                    { 3, 106, "MinCoins", "using System;\n\npublic class Solution\n{\n    public static int MinCoins(int[] coins, int amount)\n    {\n        // Menor número de moedas para o troco, ou -1.\n        return -1;\n    }\n}\n" },
                    { 1, 107, "trapWater", "function trapWater(heights) {\n  // Calcule a água acumulada entre as torres.\n  return 0;\n}\n" },
                    { 2, 107, "trap_water", "def trap_water(heights):\n    # Calcule a água acumulada entre as torres.\n    return 0\n" },
                    { 3, 107, "TrapWater", "using System;\n\npublic class Solution\n{\n    public static int TrapWater(int[] heights)\n    {\n        // Calcule a água acumulada entre as torres.\n        return 0;\n    }\n}\n" }
                });

            migrationBuilder.InsertData(
                table: "QuestProblemTests",
                columns: new[] { "Id", "ExpectedJson", "Hidden", "InputJson", "Order", "QuestProblemId" },
                values: new object[,]
                {
                    { 101, "\"Arthur Pendragon\"", false, "[\"arthur\", \"pendragon\"]", 1, 1 },
                    { 102, "\"Merlin Ambrosius\"", false, "[\"MERLIN\", \"AMBROSIUS\"]", 2, 1 },
                    { 103, "\"Lancelot Du Lac\"", false, "[\"lancelot\", \"du lac\"]", 3, 1 },
                    { 104, "\"A B\"", true, "[\"a\", \"b\"]", 4, 1 },
                    { 105, "\"Guinevere De Leodegrance\"", true, "[\"gUINEVERE\", \"de leodegrance\"]", 5, 1 },
                    { 106, "\"Morgana Le Fay\"", true, "[\"morgana\", \"LE FAY\"]", 6, 1 },
                    { 201, "18", false, "[[5, -2, 10, 0, 3]]", 1, 2 },
                    { 202, "0", false, "[[]]", 2, 2 },
                    { 203, "0", false, "[[-1, -5]]", 3, 2 },
                    { 204, "1", true, "[[1]]", 4, 2 },
                    { 205, "700", true, "[[100, 200, -300, 400]]", 5, 2 },
                    { 206, "7", true, "[[0, 0, 7]]", 6, 2 },
                    { 301, "\"agua\"", false, "[[\"fogo\", \"agua\", \"terra\", \"agua\", \"fogo\"]]", 1, 3 },
                    { 302, "\"ar\"", false, "[[\"ar\", \"fogo\", \"ar\"]]", 2, 3 },
                    { 303, "null", false, "[[\"luz\", \"sombra\"]]", 3, 3 },
                    { 304, "null", true, "[[]]", 4, 3 },
                    { 305, "\"b\"", true, "[[\"a\", \"b\", \"c\", \"b\", \"a\"]]", 5, 3 },
                    { 306, "\"x\"", true, "[[\"x\", \"x\"]]", 6, 3 },
                    { 401, "true", false, "[\"Socorram-me, subi no onibus em Marrocos\"]", 1, 4 },
                    { 402, "true", false, "[\"Ana\"]", 2, 4 },
                    { 403, "false", false, "[\"Excalibur\"]", 3, 4 },
                    { 404, "true", true, "[\"\"]", 4, 4 },
                    { 405, "true", true, "[\"A sacada da casa\"]", 5, 4 },
                    { 406, "false", true, "[\"12321x\"]", 6, 4 },
                    { 501, "[[1, 6], [8, 10], [15, 18]]", false, "[[[1, 3], [2, 6], [8, 10], [15, 18]]]", 1, 5 },
                    { 502, "[[1, 5]]", false, "[[[1, 4], [4, 5]]]", 2, 5 },
                    { 503, "[[1, 2], [5, 7]]", false, "[[[5, 7], [1, 2]]]", 3, 5 },
                    { 504, "[]", true, "[[]]", 4, 5 },
                    { 505, "[[1, 10]]", true, "[[[1, 10], [2, 3], [4, 5]]]", 5, 5 },
                    { 506, "[[1, 9]]", true, "[[[6, 8], [1, 9], [2, 4], [4, 7]]]", 6, 5 },
                    { 601, "4", false, "[[\"..#\", \"#..\", \"...\"]]", 1, 6 },
                    { 602, "-1", false, "[[\".#\", \"#.\"]]", 2, 6 },
                    { 603, "0", false, "[[\".\"]]", 3, 6 },
                    { 604, "13", true, "[[\"....\", \"###.\", \"....\", \".###\", \"....\"]]", 4, 6 },
                    { 605, "-1", true, "[[\"#.\", \"..\"]]", 5, 6 },
                    { 606, "7", true, "[[\"......\", \".####.\", \"......\"]]", 6, 6 },
                    { 10101, "4", false, "[\"Excalibur\"]", 1, 101 },
                    { 10102, "2", false, "[\"RITMO\"]", 2, 101 },
                    { 10103, "0", false, "[\"\"]", 3, 101 },
                    { 10104, "0", true, "[\"bcdfg\"]", 4, 101 },
                    { 10105, "10", true, "[\"AEIOU aeiou\"]", 5, 101 },
                    { 10106, "5", true, "[\"O rei Arthur\"]", 6, 101 },
                    { 10201, "\"chegou rei o\"", false, "[\"o rei chegou\"]", 1, 102 },
                    { 10202, "\"prata de espada\"", false, "[\"  espada   de   prata \"]", 2, 102 },
                    { 10203, "\"dragao\"", false, "[\"dragao\"]", 3, 102 },
                    { 10204, "\"\"", true, "[\"\"]", 4, 102 },
                    { 10205, "\"\"", true, "[\"   \"]", 5, 102 },
                    { 10206, "\"d c b a\"", true, "[\"a b c d\"]", 6, 102 },
                    { 10301, "2", false, "[9875]", 1, 103 },
                    { 10302, "0", false, "[0]", 2, 103 },
                    { 10303, "2", false, "[38]", 3, 103 },
                    { 10304, "9", true, "[9]", 4, 103 },
                    { 10305, "9", true, "[123456789]", 5, 103 },
                    { 10306, "1", true, "[10]", 6, 103 },
                    { 10401, "true", false, "[\"(a[b]{c})\"]", 1, 104 },
                    { 10402, "false", false, "[\"(]\"]", 2, 104 },
                    { 10403, "false", false, "[\"([)]\"]", 3, 104 },
                    { 10404, "true", true, "[\"\"]", 4, 104 },
                    { 10405, "false", true, "[\"(((\"]", 5, 104 },
                    { 10406, "true", true, "[\"{[()()]}x\"]", 6, 104 },
                    { 10501, "[\"o\", \"e\"]", false, "[\"o dragao e o cavaleiro e o rei\", 2]", 1, 105 },
                    { 10502, "[\"luz\"]", false, "[\"Luz luz SOMBRA\", 1]", 2, 105 },
                    { 10503, "[\"a\", \"b\", \"c\"]", false, "[\"a b c\", 5]", 3, 105 },
                    { 10504, "[]", true, "[\"\", 3]", 4, 105 },
                    { 10505, "[\"alfa\", \"beta\"]", true, "[\"beta alfa beta alfa gama\", 2]", 5, 105 },
                    { 10506, "[\"x\", \"y\", \"z\"]", true, "[\"x! x? y, y. z\", 3]", 6, 105 },
                    { 10601, "3", false, "[[1, 2, 5], 11]", 1, 106 },
                    { 10602, "-1", false, "[[2], 3]", 2, 106 },
                    { 10603, "0", false, "[[1], 0]", 3, 106 },
                    { 10604, "2", true, "[[1, 3, 4], 6]", 4, 106 },
                    { 10605, "-1", true, "[[5, 10], 7]", 5, 106 },
                    { 10606, "4", true, "[[2, 5, 10, 1], 27]", 6, 106 },
                    { 10701, "6", false, "[[0, 1, 0, 2, 1, 0, 1, 3, 2, 1, 2, 1]]", 1, 107 },
                    { 10702, "9", false, "[[4, 2, 0, 3, 2, 5]]", 2, 107 },
                    { 10703, "0", false, "[[]]", 3, 107 },
                    { 10704, "0", true, "[[1, 2, 3]]", 4, 107 },
                    { 10705, "3", true, "[[3, 0, 3]]", 5, 107 },
                    { 10706, "1", true, "[[5, 4, 1, 2]]", 6, 107 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmailVerificationCodes_Email_CreatedAt",
                table: "EmailVerificationCodes",
                columns: new[] { "Email", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_UserId_CreatedAt",
                table: "LedgerEntries",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PlayerModeRatings_Mode_Rating",
                table: "PlayerModeRatings",
                columns: new[] { "Mode", "Rating" });

            migrationBuilder.CreateIndex(
                name: "IX_PlayerProfiles_MasterId",
                table: "PlayerProfiles",
                column: "MasterId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestCompletions_QuestId",
                table: "QuestCompletions",
                column: "QuestId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestHintUnlocks_QuestId",
                table: "QuestHintUnlocks",
                column: "QuestId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestProblems_Kind_ReviewStatus_Difficulty_WeeklyLevel",
                table: "QuestProblems",
                columns: new[] { "Kind", "ReviewStatus", "Difficulty", "WeeklyLevel" });

            migrationBuilder.CreateIndex(
                name: "IX_QuestProblemTests_QuestProblemId_Order",
                table: "QuestProblemTests",
                columns: new[] { "QuestProblemId", "Order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Quests_Date_Slot",
                table: "Quests",
                columns: new[] { "Date", "Slot" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Quests_QuestProblemId",
                table: "Quests",
                column: "QuestProblemId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestSessions_QuestId",
                table: "QuestSessions",
                column: "QuestId");

            migrationBuilder.CreateIndex(
                name: "IX_RoleClaims_RoleId",
                table: "RoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "Roles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_QuestId",
                table: "Submissions",
                column: "QuestId");

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_UserId_CreatedAt",
                table: "Submissions",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_TerminalCommands_Command",
                table: "TerminalCommands",
                column: "Command",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserClaims_UserId",
                table: "UserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserLogins_UserId",
                table: "UserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserRoles_RoleId",
                table: "UserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "Users",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "Users",
                column: "NormalizedUserName",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmailVerificationCodes");

            migrationBuilder.DropTable(
                name: "GameModes");

            migrationBuilder.DropTable(
                name: "LedgerEntries");

            migrationBuilder.DropTable(
                name: "PlayerLeagues");

            migrationBuilder.DropTable(
                name: "PlayerModeRatings");

            migrationBuilder.DropTable(
                name: "PlayerProfiles");

            migrationBuilder.DropTable(
                name: "QuestCompletions");

            migrationBuilder.DropTable(
                name: "QuestHintUnlocks");

            migrationBuilder.DropTable(
                name: "QuestProblemHints");

            migrationBuilder.DropTable(
                name: "QuestProblemStarters");

            migrationBuilder.DropTable(
                name: "QuestProblemTests");

            migrationBuilder.DropTable(
                name: "QuestSessions");

            migrationBuilder.DropTable(
                name: "RoleClaims");

            migrationBuilder.DropTable(
                name: "Submissions");

            migrationBuilder.DropTable(
                name: "TerminalCommands");

            migrationBuilder.DropTable(
                name: "UserClaims");

            migrationBuilder.DropTable(
                name: "UserLogins");

            migrationBuilder.DropTable(
                name: "UserRoles");

            migrationBuilder.DropTable(
                name: "UserTokens");

            migrationBuilder.DropTable(
                name: "Masters");

            migrationBuilder.DropTable(
                name: "Quests");

            migrationBuilder.DropTable(
                name: "Roles");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "QuestProblems");
        }
    }
}
