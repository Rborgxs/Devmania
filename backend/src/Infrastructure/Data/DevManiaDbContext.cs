using DevMania.Domain.Academy;
using DevMania.Domain.Entities;
using DevMania.Domain.Guilds;
using DevMania.Domain.Solutions;
using DevMania.Domain.Mentor;
using DevMania.Domain.Tournaments;
using DevMania.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DevMania.Infrastructure.Data;

public class DevManiaDbContext(DbContextOptions<DevManiaDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<PlayerProfile> PlayerProfiles => Set<PlayerProfile>();
    public DbSet<Master> Masters => Set<Master>();
    public DbSet<PlayerModeRating> PlayerModeRatings => Set<PlayerModeRating>();
    public DbSet<PlayerLeague> PlayerLeagues => Set<PlayerLeague>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<GameModeSetting> GameModes => Set<GameModeSetting>();
    public DbSet<QuestProblem> QuestProblems => Set<QuestProblem>();
    public DbSet<QuestProblemTest> QuestProblemTests => Set<QuestProblemTest>();
    public DbSet<QuestProblemStarter> QuestProblemStarters => Set<QuestProblemStarter>();
    public DbSet<QuestProblemHint> QuestProblemHints => Set<QuestProblemHint>();
    public DbSet<QuestProblemFile> QuestProblemFiles => Set<QuestProblemFile>();
    public DbSet<QuestProblemLike> QuestProblemLikes => Set<QuestProblemLike>();
    public DbSet<Quest> Quests => Set<Quest>();
    public DbSet<QuestSession> QuestSessions => Set<QuestSession>();
    public DbSet<QuestHintUnlock> QuestHintUnlocks => Set<QuestHintUnlock>();
    public DbSet<QuestCompletion> QuestCompletions => Set<QuestCompletion>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<TerminalCommand> TerminalCommands => Set<TerminalCommand>();
    public DbSet<EmailVerificationCode> EmailVerificationCodes => Set<EmailVerificationCode>();
    public DbSet<DuelProblem> DuelProblems => Set<DuelProblem>();
    public DbSet<DuelProblemTest> DuelProblemTests => Set<DuelProblemTest>();
    public DbSet<PlacementChallenge> PlacementChallenges => Set<PlacementChallenge>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<MatchPlayer> MatchPlayers => Set<MatchPlayer>();
    public DbSet<MatchRound> MatchRounds => Set<MatchRound>();
    public DbSet<RecentChallenge> RecentChallenges => Set<RecentChallenge>();
    public DbSet<PlayerReport> PlayerReports => Set<PlayerReport>();
    public DbSet<LeagueWeek> LeagueWeeks => Set<LeagueWeek>();
    public DbSet<LeagueGroup> LeagueGroups => Set<LeagueGroup>();
    public DbSet<LeagueGroupMember> LeagueGroupMembers => Set<LeagueGroupMember>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<InventoryItem> Inventory => Set<InventoryItem>();
    public DbSet<EquippedItem> EquippedItems => Set<EquippedItem>();
    public DbSet<FixProject> FixProjects => Set<FixProject>();
    public DbSet<FixProjectFile> FixProjectFiles => Set<FixProjectFile>();
    public DbSet<FixProjectTest> FixProjectTests => Set<FixProjectTest>();
    public DbSet<FixVariant> FixVariants => Set<FixVariant>();
    public DbSet<StyleTemplate> StyleTemplates => Set<StyleTemplate>();
    public DbSet<PetState> PetStates => Set<PetState>();
    public DbSet<PlayerStreak> PlayerStreaks => Set<PlayerStreak>();
    public DbSet<PlayerSettings> PlayerSettings => Set<PlayerSettings>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<Friendship> Friendships => Set<Friendship>();
    public DbSet<PlayerTopicStat> PlayerTopicStats => Set<PlayerTopicStat>();
    public DbSet<MentorRecommendation> MentorRecommendations => Set<MentorRecommendation>();
    public DbSet<MentorState> MentorStates => Set<MentorState>();
    public DbSet<FreeTrainingCredit> FreeTrainingCredits => Set<FreeTrainingCredit>();
    public DbSet<TrainingProblem> TrainingProblems => Set<TrainingProblem>();
    public DbSet<TrainingProblemTest> TrainingProblemTests => Set<TrainingProblemTest>();
    public DbSet<TrainingSession> TrainingSessions => Set<TrainingSession>();
    public DbSet<TrainingSessionItem> TrainingSessionItems => Set<TrainingSessionItem>();
    public DbSet<Guild> Guilds => Set<Guild>();
    public DbSet<GuildMember> GuildMembers => Set<GuildMember>();
    public DbSet<GuildInvite> GuildInvites => Set<GuildInvite>();
    public DbSet<GuildActivity> GuildActivities => Set<GuildActivity>();
    public DbSet<GuildReward> GuildRewards => Set<GuildReward>();
    public DbSet<WorldEvent> WorldEvents => Set<WorldEvent>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<QuestSolution> QuestSolutions => Set<QuestSolution>();
    public DbSet<SolutionLike> SolutionLikes => Set<SolutionLike>();
    public DbSet<SolutionComment> SolutionComments => Set<SolutionComment>();
    public DbSet<Tournament> Tournaments => Set<Tournament>();
    public DbSet<TournamentEntry> TournamentEntries => Set<TournamentEntry>();
    public DbSet<TournamentMatch> TournamentMatches => Set<TournamentMatch>();
    public DbSet<TournamentPrize> TournamentPrizes => Set<TournamentPrize>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Nomes das tabelas do Identity ("Users"), sem o prefixo AspNet.
        builder.Entity<ApplicationUser>().ToTable("Users");
        builder.Entity<IdentityRole<Guid>>().ToTable("Roles");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");

        builder.ApplyConfigurationsFromAssembly(typeof(DevManiaDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Datas sempre em UTC no banco.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateOnly>().HaveConversion<DateOnlyConverter>().HaveColumnType("date");
    }
}
