using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Auth;
using DevMania.Application.Features.Players;
using DevMania.Application.Tests.Fakes;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;

namespace DevMania.Application.Tests.Features;

public class AuthServiceTests
{
    private const string Email = "arthur@exemplo.com";

    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 16, 15, 0, 0, TimeSpan.Zero));
    private readonly FakeIdentityService identity = new();
    private readonly InMemoryEmailCodes codes = new();
    private readonly InMemoryPlayers players = new();
    private readonly InMemoryLedger ledger = new();
    private readonly InMemoryMasters masters = new();
    private readonly InMemorySocial social = new();
    private readonly InMemoryShop shop = new();
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly CapturingEmailSender email = new();
    private readonly FixedRandom random = new(code: "482915");
    private readonly AuthService auth;

    public AuthServiceTests()
    {
        var calendar = new GameCalendar(time);
        var playerService = new PlayerService(identity, players, masters, social, shop, unitOfWork, calendar);
        auth = new AuthService(identity, codes, players, ledger, masters, unitOfWork, new FakeJwtTokenService(),
            email, random, calendar, playerService, social, shop, NullLogger<AuthService>.Instance);
        shop.Items.AddRange([
            Item.CreateStarter(28, "Cavaleiro", "", ItemSlot.Skin, "cavaleiro-1"),
            Item.CreateStarter(29, "Vampiro", "", ItemSlot.Skin, "monstro-1"),
            Item.CreateStarter(30, "Orc", "", ItemSlot.Skin, "orc-1"),
            Item.Create(31, "Cavaleiro de Prata", "", ItemType.Skin, ItemSlot.Skin, ItemRarity.Rare, 120, 0, "cavaleiro-2")
        ]);
    }

    private Task SendCode(string address = Email) =>
        auth.SendEmailCodeAsync(new SendEmailCodeRequest { Email = address }, CancellationToken.None);

    private Task<AuthResponse> Register(string code = "482915", string userName = "arthur", int? masterId = 7, string password = "excalibur1") =>
        auth.RegisterAsync(new RegisterRequest
        {
            Email = Email,
            Code = code,
            Password = password,
            UserName = userName,
            DisplayName = "Arthur Pendragon",
            MasterId = masterId
        }, CancellationToken.None);

    [Fact]
    public async Task Register_GrantsTheStarterSkins_WithTheKnightEquipped()
    {
        await SendCode();
        var response = await Register();

        Assert.Equal([28, 29, 30], shop.Inventory.Select(i => i.ItemId).Order());
        var equipped = Assert.Single(shop.Equipped);
        Assert.Equal((ItemSlot.Skin, 28), (equipped.Slot, equipped.ItemId));
        Assert.Equal("cavaleiro-1", response.Player.Skin);
    }

    [Fact]
    public async Task Register_SendsTheWelcome_FromTheChosenMaster()
    {
        await SendCode();
        var response = await Register();

        var message = Assert.Single(social.Messages);
        Assert.Equal((InboxKind.Welcome, (DateTime?)null), (message.Kind, message.ReadAt));
        Assert.Contains("Arthur Pendragon", message.Title);
        Assert.StartsWith("Ronald", message.Body);
    }

    [Fact]
    public async Task SendEmailCode_SendsCodeAndStoresOnlyTheHash()
    {
        await SendCode("  Arthur@Exemplo.com ");

        var message = Assert.Single(email.Sent);
        Assert.Equal(Email, message.To);
        Assert.Contains("482915", message.TextBody);

        var stored = Assert.Single(codes.Codes);
        Assert.Equal(Email, stored.Email);
        Assert.DoesNotContain("482915", stored.CodeHash);
        Assert.Equal(time.Now.UtcDateTime.AddMinutes(15), stored.ExpiresAt);
    }

    [Fact]
    public async Task SendEmailCode_ForExistingAccount_IsConflict()
    {
        identity.Seed(Email, "outro", "senha12345");
        var ex = await Assert.ThrowsAsync<AppException>(() => SendCode());
        Assert.Equal("email_in_use", ex.Code);
        Assert.Empty(email.Sent);
    }

    [Fact]
    public async Task SendEmailCode_TwiceWithinAMinute_IsRateLimited()
    {
        await SendCode();
        time.Advance(TimeSpan.FromSeconds(30));

        var ex = await Assert.ThrowsAsync<AppException>(() => SendCode());
        Assert.Equal(AppErrorKind.TooManyRequests, ex.Kind);

        time.Advance(TimeSpan.FromSeconds(31));
        await SendCode();
        Assert.Equal(2, email.Sent.Count);
    }

    [Fact]
    public async Task SendEmailCode_SmtpFailure_IsUnavailable()
    {
        email.Fail = true;
        var ex = await Assert.ThrowsAsync<AppException>(() => SendCode());
        Assert.Equal(AppErrorKind.Unavailable, ex.Kind);
    }

    [Fact]
    public async Task VerifyEmailCode_RightCode_DoesNotConsume()
    {
        await SendCode();
        await auth.VerifyEmailCodeAsync(new VerifyEmailCodeRequest { Email = Email, Code = "482915" }, CancellationToken.None);

        Assert.Null(codes.Codes.Single().ConsumedAt);
    }

    [Fact]
    public async Task VerifyEmailCode_WrongCode_CountsAttemptsUntilBlocked()
    {
        await SendCode();
        var wrong = new VerifyEmailCodeRequest { Email = Email, Code = "000000" };

        for (var i = 1; i <= 5; i++)
        {
            var ex = await Assert.ThrowsAsync<AppException>(() => auth.VerifyEmailCodeAsync(wrong, CancellationToken.None));
            Assert.Equal("wrong_code", ex.Code);
        }

        // Depois de 5 erros, nem o código certo vale mais.
        var blocked = await Assert.ThrowsAsync<AppException>(() =>
            auth.VerifyEmailCodeAsync(new VerifyEmailCodeRequest { Email = Email, Code = "482915" }, CancellationToken.None));
        Assert.Equal("invalid_code", blocked.Code);
    }

    [Fact]
    public async Task VerifyEmailCode_Expired_IsInvalid()
    {
        await SendCode();
        time.Advance(TimeSpan.FromMinutes(16));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            auth.VerifyEmailCodeAsync(new VerifyEmailCodeRequest { Email = Email, Code = "482915" }, CancellationToken.None));
        Assert.Equal("invalid_code", ex.Code);
    }

    [Fact]
    public async Task Register_CreatesPlayerWith50Gold500RatingsAndNoLeague()
    {
        await SendCode();
        var response = await Register();

        Assert.StartsWith("token-", response.AccessToken);
        Assert.Equal("arthur", response.Player.UserName);
        Assert.Equal("Arthur Pendragon", response.Player.DisplayName);
        Assert.Equal(50, response.Player.Gold);
        Assert.Equal(7, response.Player.Master?.Id);
        Assert.Null(response.Player.League.League);
        Assert.False(response.Player.League.PlacementDone);
        // Na liga o rating fica oculto, mas o próprio jogador já vê o seu (inicial, 500).
        Assert.False(response.Player.League.RatingVisible);
        Assert.Equal(500, response.Player.Ratings.Overall);

        var userId = response.Player.UserId;
        var bonus = Assert.Single(ledger.Entries);
        Assert.Equal((userId, Currency.Gold, 50, LedgerReason.SignupBonus), (bonus.UserId, bonus.Currency, bonus.Amount, bonus.Reason));

        var ratings = players.Ratings.Where(r => r.UserId == userId).ToList();
        Assert.Equal(3, ratings.Count);
        Assert.All(ratings, r => Assert.Equal(500, r.Rating));

        Assert.NotNull(codes.Codes.Single().ConsumedAt);
        Assert.Equal(1, unitOfWork.TransactionCount);
    }

    [Fact]
    public async Task Register_CodeCannotBeReused()
    {
        await SendCode();
        await Register();

        var ex = await Assert.ThrowsAsync<AppException>(() => Register(userName: "outro"));
        Assert.Equal("invalid_code", ex.Code);
    }

    [Fact]
    public async Task Register_WithoutRequestingCode_IsInvalid()
    {
        var ex = await Assert.ThrowsAsync<AppException>(() => Register());
        Assert.Equal("invalid_code", ex.Code);
    }

    [Fact]
    public async Task Register_UnknownMaster_IsRejected()
    {
        await SendCode();
        var ex = await Assert.ThrowsAsync<AppException>(() => Register(masterId: 99));
        Assert.Equal("master_not_found", ex.Code);
        Assert.Empty(players.Profiles);
    }

    [Fact]
    public async Task Register_TakenUserName_IsConflict()
    {
        identity.Seed("lancelot@exemplo.com", "arthur", "senha12345");
        await SendCode();

        var ex = await Assert.ThrowsAsync<AppException>(() => Register());
        Assert.Equal("username_in_use", ex.Code);
    }

    [Fact]
    public async Task Register_WeakPassword_ReturnsFieldErrors()
    {
        await SendCode();
        var ex = await Assert.ThrowsAsync<AppException>(() => Register(password: "semnumeros"));

        Assert.Equal("invalid_account", ex.Code);
        Assert.NotNull(ex.Errors);
        Assert.True(ex.Errors!.ContainsKey("password"));
        Assert.Empty(players.Profiles);
    }

    [Fact]
    public async Task Login_ByUserNameOrEmail()
    {
        await SendCode();
        await Register();

        var byName = await auth.LoginAsync(new LoginRequest { Login = "arthur", Password = "excalibur1" }, CancellationToken.None);
        var byEmail = await auth.LoginAsync(new LoginRequest { Login = Email, Password = "excalibur1" }, CancellationToken.None);

        Assert.Equal(byName.Player.UserId, byEmail.Player.UserId);
        Assert.Equal(50, byName.Player.Gold);
    }

    [Fact]
    public async Task Login_WrongPassword_IsUnauthorized_ThenLockedOut()
    {
        await SendCode();
        await Register();
        var wrong = new LoginRequest { Login = "arthur", Password = "errada123" };

        for (var i = 0; i < 5; i++)
        {
            var ex = await Assert.ThrowsAsync<AppException>(() => auth.LoginAsync(wrong, CancellationToken.None));
            Assert.Equal(AppErrorKind.Unauthorized, ex.Kind);
        }

        var locked = await Assert.ThrowsAsync<AppException>(() => auth.LoginAsync(wrong, CancellationToken.None));
        Assert.Equal("locked_out", locked.Code);
    }

    [Theory]
    [InlineData("merlin", true)]
    [InlineData("arthur", false)]   // já existe
    [InlineData("ARTHUR", false)]   // sem diferença de maiúsculas
    [InlineData("ab", false)]       // curto demais
    [InlineData("joão", false)]     // acento
    [InlineData(null, false)]
    public async Task CheckUserName(string? userName, bool available)
    {
        identity.Seed("rei@exemplo.com", "arthur", "senha12345");
        var result = await auth.CheckUserNameAsync(userName, CancellationToken.None);

        Assert.Equal(available, result.Available);
        Assert.Equal(available, result.Message is null);
    }

    [Fact]
    public void HashCode_DependsOnIdAndCode()
    {
        var id = Guid.NewGuid();
        Assert.Equal(AuthService.HashCode(id, "123456"), AuthService.HashCode(id, "123456"));
        Assert.NotEqual(AuthService.HashCode(id, "123456"), AuthService.HashCode(id, "123457"));
        Assert.NotEqual(AuthService.HashCode(id, "123456"), AuthService.HashCode(Guid.NewGuid(), "123456"));
    }
}
