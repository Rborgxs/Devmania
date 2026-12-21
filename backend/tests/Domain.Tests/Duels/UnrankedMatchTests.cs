using DevMania.Domain.Duels;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Tests.Duels;

public class UnrankedMatchTests
{
    private static readonly DuelParticipant A = new(Guid.NewGuid(), "Arthur", 700);
    private static readonly DuelParticipant B = new(Guid.NewGuid(), "Morgana", 650);

    [Theory]
    [InlineData(MatchKind.Friendly)]
    [InlineData(MatchKind.Tournament)]
    public void GuildAndTournament_UseTheRankedRules(MatchKind kind)
    {
        var match = DuelMatch.CreateUnranked(Guid.NewGuid(), A, B, GameMode.Fix, kind);

        Assert.Equal((kind, GameMode.Fix), (match.Kind, match.Mode));
        Assert.Equal([A.UserId, B.UserId], match.PlayerOrder);
    }

    [Theory]
    [InlineData(MatchKind.Ranked)]
    [InlineData(MatchKind.Placement)]
    public void OtherKinds_AreRefused(MatchKind kind) =>
        Assert.Throws<ArgumentException>(() => DuelMatch.CreateUnranked(Guid.NewGuid(), A, B, GameMode.Fit, kind));

    [Fact]
    public void NobodyDuelsThemselves() =>
        Assert.Throws<ArgumentException>(() => DuelMatch.CreateUnranked(Guid.NewGuid(), A, A, GameMode.Fit, MatchKind.Tournament));

    [Fact]
    public void BotsOnlyPlayThePlacement() =>
        Assert.Throws<ArgumentException>(() => DuelMatch.CreateUnranked(Guid.NewGuid(), A, new DuelParticipant(Guid.NewGuid(), "Bot", 500, IsBot: true),
            GameMode.Fit, MatchKind.Friendly));
}
