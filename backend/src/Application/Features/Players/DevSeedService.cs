using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Features.Auth;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Application.Features.Players;

public sealed record DevSeedRequest
{
    public int Count { get; init; } = 4;
    public string Prefix { get; init; } = "teste";
    public string Password { get; init; } = DevSeedService.DefaultPassword;
    public League League { get; init; } = League.Pedra;
    public int Division { get; init; } = 3;
    public int Gold { get; init; } = 500;
    public int Jewels { get; init; }
    // Liga as contas novas como amigas entre si (e de quem chamou a rota, se estiver logado).
    public bool Friends { get; init; } = true;
}

public sealed record DevSeedAccountDto(Guid UserId, string UserName, string Email, string Password);

public sealed record DevSeedResultDto(IReadOnlyList<DevSeedAccountDto> Accounts, int Friendships);

// Contas de teste em lote (só Development e Testing): o mesmo cadastro de um jogador novo, sem o código de e-mail,
// já com liga, saldo e amizades aceitas.
public sealed class DevSeedService(
    AuthService auth,
    IIdentityService identity,
    IPlayerRepository players,
    IMasterRepository masters,
    ILedgerRepository ledger,
    ISocialRepository social,
    IUnitOfWork unitOfWork,
    GameCalendar calendar)
{
    public const string DefaultPassword = "teste1234";
    public const int MaxCount = 20;
    public const string EmailDomain = "devmania.test";

    public async Task<DevSeedResultDto> SeedAsync(DevSeedRequest request, Guid? callerId, CancellationToken cancellationToken)
    {
        if (request.Count is < 1 or > MaxCount)
        {
            throw AppException.Validation("invalid_count", $"Crie de 1 a {MaxCount} contas por vez.");
        }

        var prefix = (request.Prefix ?? string.Empty).Trim().ToLowerInvariant();
        if (prefix.Length is < 3 or > 12 || !prefix.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c)))
        {
            throw AppException.Validation("invalid_prefix", "O prefixo tem de 3 a 12 letras minúsculas ou números.");
        }

        if (!Enum.IsDefined(request.League) || request.Division < 1 || request.Division > LeagueRules.DivisionCount(request.League))
        {
            throw AppException.Validation("invalid_division", $"{request.League} tem divisões de 1 a {LeagueRules.DivisionCount(request.League)}.");
        }

        if (request.Gold < 0 || request.Jewels < 0)
        {
            throw AppException.Validation("invalid_amount", "Ouro e joias não podem ser negativos.");
        }

        var masterIds = (await masters.ListAsync(cancellationToken)).Select(m => m.Id).ToList();
        var names = await FreeNamesAsync(prefix, request.Count, cancellationToken);

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var now = calendar.UtcNow;
            var accounts = new List<DevSeedAccountDto>();
            for (var i = 0; i < names.Count; i++)
            {
                var userName = names[i];
                var email = $"{userName}@{EmailDomain}";
                int? masterId = masterIds.Count > 0 ? masterIds[i % masterIds.Count] : null;
                var userId = await auth.CreateAccountAsync(email, userName, request.Password, userName, masterId, ct);
                await unitOfWork.SaveChangesAsync(ct);

                var league = await players.GetLeagueAsync(userId, ct);
                league?.ForceDivision(request.League, request.Division);
                var profile = await players.GetProfileAsync(userId, ct);
                if (profile is not null && request.Gold > 0) ledger.Add(profile.Post(Currency.Gold, request.Gold, LedgerReason.DevGrant, null, null, now));
                if (profile is not null && request.Jewels > 0) ledger.Add(profile.Post(Currency.Jewel, request.Jewels, LedgerReason.DevGrant, null, null, now));
                accounts.Add(new DevSeedAccountDto(userId, userName, email, request.Password));
            }

            var friendships = 0;
            if (request.Friends)
            {
                var ids = accounts.Select(a => a.UserId).ToList();
                if (callerId is { } caller) ids.Add(caller);
                for (var a = 0; a < ids.Count; a++)
                {
                    for (var b = a + 1; b < ids.Count; b++)
                    {
                        if (await social.FindFriendshipAsync(ids[a], ids[b], ct) is { } existing)
                        {
                            if (existing.Status == FriendshipStatus.Pending) existing.Accept(existing.AddresseeId, now);
                            continue;
                        }

                        var friendship = Friendship.Invite(ids[a], ids[b], now);
                        friendship.Accept(ids[b], now);
                        social.Add(friendship);
                        friendships++;
                    }
                }
            }

            await unitOfWork.SaveChangesAsync(ct);
            return new DevSeedResultDto(accounts, friendships);
        }, cancellationToken);
    }

    // teste1, teste2… pulando os nomes que já existem.
    private async Task<List<string>> FreeNamesAsync(string prefix, int count, CancellationToken cancellationToken)
    {
        var names = new List<string>();
        for (var n = 1; names.Count < count && n < 10_000; n++)
        {
            var candidate = $"{prefix}{n}";
            if (!await identity.UserNameInUseAsync(candidate, cancellationToken)) names.Add(candidate);
        }

        return names;
    }
}
