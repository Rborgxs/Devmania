using DevMania.Application.Abstractions;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Tests.Fakes;

/// <summary>Relógio controlado pelo teste.</summary>
public sealed class FakeTimeProvider(DateTimeOffset start) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = start;
    public override DateTimeOffset GetUtcNow() => Now;
    public void Advance(TimeSpan by) => Now += by;
}

public sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }
    public int TransactionCount { get; private set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.CompletedTask;
    }

    public void ClearTracking()
    {
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
    {
        TransactionCount++;
        return await operation(cancellationToken);
    }
}

public sealed class InMemoryPlayers : IPlayerRepository
{
    public List<PlayerProfile> Profiles { get; } = [];
    public List<PlayerModeRating> Ratings { get; } = [];
    public List<PlayerLeague> Leagues { get; } = [];

    public Task<PlayerProfile?> GetProfileAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Profiles.SingleOrDefault(p => p.UserId == userId));

    public Task<IReadOnlyList<PlayerModeRating>> GetRatingsAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PlayerModeRating>>(Ratings.Where(r => r.UserId == userId).ToList());

    public Task<PlayerLeague?> GetLeagueAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Leagues.SingleOrDefault(l => l.UserId == userId));

    public void Add(PlayerProfile profile) => Profiles.Add(profile);
    public void AddRatings(IEnumerable<PlayerModeRating> ratings) => Ratings.AddRange(ratings);
    public void Add(PlayerLeague league) => Leagues.Add(league);

    public Task<IReadOnlyDictionary<Guid, PlayerCard>> GetCardsAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.ToHashSet();
        return Task.FromResult<IReadOnlyDictionary<Guid, PlayerCard>>(Profiles
            .Where(p => ids.Contains(p.UserId))
            .ToDictionary(p => p.UserId, p => new PlayerCard(p.UserId, p.DisplayName, null)));
    }

    public Task<IReadOnlyDictionary<Guid, IReadOnlyDictionary<GameMode, int>>> GetRatingsAsync(IEnumerable<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var ids = userIds.ToHashSet();
        return Task.FromResult<IReadOnlyDictionary<Guid, IReadOnlyDictionary<GameMode, int>>>(Ratings
            .Where(r => ids.Contains(r.UserId))
            .GroupBy(r => r.UserId)
            .ToDictionary(g => g.Key, g => (IReadOnlyDictionary<GameMode, int>)g.ToDictionary(r => r.Mode, r => r.Rating)));
    }

    public Task<IReadOnlyDictionary<Guid, PlayerLeague>> GetLeaguesAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.ToHashSet();
        return Task.FromResult<IReadOnlyDictionary<Guid, PlayerLeague>>(Leagues.Where(l => ids.Contains(l.UserId)).ToDictionary(l => l.UserId));
    }

    public Task<IReadOnlyList<Guid>> GetUserIdsInLeagueAsync(League league, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Guid>>(Leagues.Where(l => l.League == league).Select(l => l.UserId).ToList());
}

public sealed class InMemoryLedger : ILedgerRepository
{
    public List<LedgerEntry> Entries { get; } = [];
    public void Add(LedgerEntry entry) => Entries.Add(entry);
}

public sealed class InMemoryMasters : IMasterRepository
{
    public List<Master> Masters { get; } =
    [
        new(1, "Cauã", "Ninja", "Veloz.", "assets/characters/caua_default.png", [new MasterTrait("", "Calmo")]),
        new(7, "Ronald", "Cavaleiro Real", "Leal.", "assets/characters/ronald_default.png", [])
    ];

    public Task<IReadOnlyList<Master>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Master>>(Masters);

    public Task<Master?> GetAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(Masters.SingleOrDefault(m => m.Id == id));
}

public sealed class InMemoryEmailCodes : IEmailVerificationRepository
{
    public List<EmailVerificationCode> Codes { get; } = [];

    public Task<EmailVerificationCode?> GetLatestAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        Task.FromResult(Codes.Where(c => c.Email == normalizedEmail).OrderByDescending(c => c.CreatedAt).FirstOrDefault());

    public void Add(EmailVerificationCode code) => Codes.Add(code);
}

/// <summary>Identity em memória, com senha em texto puro e bloqueio após 5 erros.</summary>
public sealed class FakeIdentityService : IIdentityService
{
    private sealed record Account(UserAccount User, string Password)
    {
        public int Failures { get; set; }
    }

    private readonly List<Account> accounts = [];

    public UserAccount Seed(string email, string userName, string password)
    {
        var user = new UserAccount(Guid.NewGuid(), userName, email);
        accounts.Add(new Account(user, password));
        return user;
    }

    public Task<bool> EmailInUseAsync(string email, CancellationToken cancellationToken) =>
        Task.FromResult(accounts.Any(a => string.Equals(a.User.Email, email, StringComparison.OrdinalIgnoreCase)));

    public Task<bool> UserNameInUseAsync(string userName, CancellationToken cancellationToken) =>
        Task.FromResult(accounts.Any(a => string.Equals(a.User.UserName, userName, StringComparison.OrdinalIgnoreCase)));

    public Task<CreateUserResult> CreateUserAsync(string email, string userName, string password, CancellationToken cancellationToken)
    {
        if (!password.Any(char.IsDigit))
        {
            return Task.FromResult(new CreateUserResult(false, Guid.Empty,
                new Dictionary<string, string[]> { ["password"] = ["A senha precisa ter pelo menos um número."] }));
        }

        var user = Seed(email, userName, password);
        return Task.FromResult(new CreateUserResult(true, user.Id, new Dictionary<string, string[]>()));
    }

    public Task<CredentialCheckResult> CheckCredentialsAsync(string login, string password, CancellationToken cancellationToken)
    {
        var account = accounts.SingleOrDefault(a =>
            string.Equals(a.User.Email, login, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a.User.UserName, login, StringComparison.OrdinalIgnoreCase));

        if (account is null)
        {
            return Task.FromResult(new CredentialCheckResult(CredentialCheckStatus.InvalidCredentials, null));
        }

        if (account.Failures >= 5)
        {
            return Task.FromResult(new CredentialCheckResult(CredentialCheckStatus.LockedOut, null));
        }

        if (account.Password != password)
        {
            account.Failures++;
            return Task.FromResult(new CredentialCheckResult(CredentialCheckStatus.InvalidCredentials, null));
        }

        return Task.FromResult(new CredentialCheckResult(CredentialCheckStatus.Success, account.User));
    }

    public Task<UserAccount?> FindByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(accounts.SingleOrDefault(a => a.User.Id == userId)?.User);

    public Task<UserAccount?> FindByUserNameAsync(string userName, CancellationToken cancellationToken) =>
        Task.FromResult(accounts.SingleOrDefault(a => string.Equals(a.User.UserName, userName, StringComparison.OrdinalIgnoreCase))?.User);
}

public sealed class FakeJwtTokenService : IJwtTokenService
{
    public AccessToken Create(UserAccount user) => new($"token-{user.Id}", new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc));
}

public sealed class CapturingEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];
    public bool Fail { get; set; }

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (Fail)
        {
            throw new InvalidOperationException("SMTP fora do ar");
        }

        Sent.Add(message);
        return Task.CompletedTask;
    }
}

public sealed class FixedRandom(double value = 0.0, string code = "123456") : IRandomSource
{
    public double Value { get; set; } = value;
    public string Code { get; set; } = code;
    public double NextDouble() => Value;
    public string NumericCode(int digits) => Code;
}
