using System.Security.Cryptography;
using System.Text;
using DevMania.Application.Abstractions;
using DevMania.Application.Common;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Players;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace DevMania.Application.Features.Auth;

public sealed partial class AuthService(
    IIdentityService identity,
    IEmailVerificationRepository verificationCodes,
    IPlayerRepository players,
    ILedgerRepository ledger,
    IMasterRepository masters,
    IUnitOfWork unitOfWork,
    IJwtTokenService tokens,
    IEmailSender emailSender,
    IRandomSource random,
    GameCalendar calendar,
    PlayerService playerService,
    ISocialRepository social,
    IShopRepository shop,
    ILogger<AuthService> logger)
{
    public static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);

    public async Task SendEmailCodeAsync(SendEmailCodeRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);

        if (await identity.EmailInUseAsync(email, cancellationToken))
        {
            throw AppException.Conflict("email_in_use", "Já existe uma conta com este e-mail.");
        }

        var now = calendar.UtcNow;
        var latest = await verificationCodes.GetLatestAsync(email, cancellationToken);
        if (latest is not null && now - latest.CreatedAt < ResendCooldown)
        {
            throw new AppException(AppErrorKind.TooManyRequests, "code_cooldown", "Aguarde um minuto antes de pedir outro código.");
        }

        var code = random.NumericCode(EmailVerificationCode.CodeLength);
        var id = Guid.NewGuid();
        verificationCodes.Add(new EmailVerificationCode(id, email, HashCode(id, code), now));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await emailSender.SendAsync(BuildCodeEmail(email, code), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Falha ao enviar o código de verificação para {Email}", email);
            throw new AppException(AppErrorKind.Unavailable, "email_unavailable", "Não foi possível enviar o e-mail agora. Tente de novo em instantes.");
        }
    }

    // As skins de nível 1 entram no inventário, com a primeira equipada.
    private async Task GrantStarterSkinsAsync(Guid userId, DateTime now, CancellationToken ct)
    {
        var starters = await shop.GetStarterItemsAsync(ct);
        foreach (var item in starters)
        {
            shop.Add(InventoryItem.Grant(userId, item, now));
        }

        if (starters.FirstOrDefault(i => i.Slot == ItemSlot.Skin) is { } first)
        {
            shop.Add(EquippedItem.Equip(userId, first));
        }
    }

    private async Task<InboxMessage> WelcomeAsync(Guid userId, string displayName, int? masterId, DateTime now, CancellationToken ct)
    {
        var master = masterId is { } id ? await masters.GetAsync(id, ct) : null;
        var from = master?.Name ?? "O reino";
        return InboxMessage.Create(userId, InboxKind.Welcome, $"Bem-vindo ao DevMania, {displayName}!",
            $"{from} aqui. Comece pelas quests da Masmorra, faça a colocação na Arena e explore o Mapa. " +
            "Volte todo dia: a ofensiva rende ouro a cada 7 dias seguidos.", now);
    }

    public async Task VerifyEmailCodeAsync(VerifyEmailCodeRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var code = await verificationCodes.GetLatestAsync(email, cancellationToken);
        await CheckCodeAsync(code, request.Code, cancellationToken);
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var userName = request.UserName.Trim();

        if (request.MasterId is { } masterId && await masters.GetAsync(masterId, cancellationToken) is null)
        {
            throw AppException.Validation("master_not_found", "Mestre não encontrado.");
        }

        var code = await verificationCodes.GetLatestAsync(email, cancellationToken);
        await CheckCodeAsync(code, request.Code, cancellationToken);

        if (await identity.EmailInUseAsync(email, cancellationToken))
        {
            throw AppException.Conflict("email_in_use", "Já existe uma conta com este e-mail.");
        }

        if (await identity.UserNameInUseAsync(userName, cancellationToken))
        {
            throw AppException.Conflict("username_in_use", "Este nome de usuário já está em uso.");
        }

        var userId = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var id = await CreateAccountAsync(email, userName, request.Password, request.DisplayName, request.MasterId, ct);
            var verification = await verificationCodes.GetLatestAsync(email, ct);
            verification?.Consume(calendar.UtcNow);
            await unitOfWork.SaveChangesAsync(ct);
            return id;
        }, cancellationToken);

        logger.LogInformation("Conta criada para o usuário {UserId}", userId);
        // Relê a conta: o token leva o SecurityStamp que o cadastro acabou de gerar.
        var account = await identity.FindByIdAsync(userId, cancellationToken) ?? new UserAccount(userId, userName, email);
        return await IssueTokenAsync(account, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await identity.CheckCredentialsAsync(request.Login.Trim(), request.Password, cancellationToken);

        return result.Status switch
        {
            CredentialCheckStatus.Success => await IssueTokenAsync(result.User!, cancellationToken),
            CredentialCheckStatus.LockedOut => throw new AppException(AppErrorKind.TooManyRequests, "locked_out",
                "Muitas tentativas de login. Tente de novo em alguns minutos."),
            _ => throw new AppException(AppErrorKind.Unauthorized, "invalid_credentials", "E-mail, usuário ou senha incorretos.")
        };
    }

    public async Task<UserNameAvailabilityResponse> CheckUserNameAsync(string? userName, CancellationToken cancellationToken)
    {
        var value = userName?.Trim() ?? string.Empty;
        if (!UserNamePattern().IsMatch(value))
        {
            return new UserNameAvailabilityResponse(value, false,
                "Use de 3 a 20 caracteres: letras sem acento, números, ponto, hífen ou sublinhado.");
        }

        return await identity.UserNameInUseAsync(value, cancellationToken)
            ? new UserNameAvailabilityResponse(value, false, "Este nome de usuário já está em uso.")
            : new UserNameAvailabilityResponse(value, true, null);
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"^[a-zA-Z0-9_.-]{3,20}$")]
    private static partial System.Text.RegularExpressions.Regex UserNamePattern();

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static string HashCode(Guid id, string code)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{id:N}:{code}"));
        return Convert.ToHexString(bytes);
    }

    private async Task CheckCodeAsync(EmailVerificationCode? stored, string code, CancellationToken cancellationToken)
    {
        if (stored is null || !stored.CanBeTried(calendar.UtcNow))
        {
            throw AppException.Validation("invalid_code", "Código inválido ou expirado. Peça um novo código.");
        }

        var expected = Convert.FromHexString(stored.CodeHash);
        var actual = Convert.FromHexString(HashCode(stored.Id, code.Trim()));
        if (CryptographicOperations.FixedTimeEquals(expected, actual))
        {
            return;
        }

        stored.RegisterFailedAttempt();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var left = EmailVerificationCode.MaxAttempts - stored.Attempts;
        var message = left > 0
            ? $"Código incorreto. Você ainda tem {left} tentativa(s)."
            : "Código incorreto. As tentativas acabaram: peça um novo código.";
        throw AppException.Validation("wrong_code", message);
    }

    // Cria a conta com tudo o que um jogador novo recebe (bônus, ratings, liga sem colocação, skins de brinde e a
    // mensagem de boas-vindas). Chamado dentro da transação de quem cadastra: o cadastro e o seed de dev.
    public async Task<Guid> CreateAccountAsync(string email, string userName, string password, string displayName, int? masterId,
        CancellationToken cancellationToken)
    {
        var created = await identity.CreateUserAsync(email, userName, password, cancellationToken);
        if (!created.Succeeded)
        {
            throw AppException.Validation("invalid_account", "Não foi possível criar a conta. Confira os campos.", created.Errors);
        }

        var now = calendar.UtcNow;
        var profile = PlayerProfile.Create(created.UserId, displayName, masterId, now);
        players.Add(profile);
        ledger.Add(profile.GrantSignupBonus(now));
        players.AddRatings(PlayerModeRating.CreateInitial(created.UserId));
        players.Add(PlayerLeague.CreateUnplaced(created.UserId));
        await GrantStarterSkinsAsync(created.UserId, now, cancellationToken);
        social.Add(await WelcomeAsync(created.UserId, displayName, masterId, now, cancellationToken));
        return created.UserId;
    }

    // Troca a senha e devolve um token novo: a sessão atual continua e as outras caem.
    public async Task<AuthResponse> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (string.Equals(request.CurrentPassword, request.NewPassword, StringComparison.Ordinal))
        {
            throw AppException.Validation("same_password", "A nova senha precisa ser diferente da atual.");
        }

        var result = await identity.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword, cancellationToken);
        switch (result.Status)
        {
            case PasswordChangeStatus.WrongPassword:
                throw AppException.Validation("wrong_password", "A senha atual não confere.");
            case PasswordChangeStatus.Invalid:
                throw AppException.Validation("invalid_password", "A nova senha não segue as regras.", result.Errors);
        }

        var account = await identity.FindByIdAsync(userId, cancellationToken)
            ?? throw AppException.NotFound("player_not_found", "Jogador não encontrado.");
        return await IssueTokenAsync(account, cancellationToken);
    }

    // Sair de todos os dispositivos: o SecurityStamp muda e nenhum token emitido antes vale mais (inclusive este).
    public Task LogoutAllAsync(Guid userId, CancellationToken cancellationToken) =>
        identity.RevokeSessionsAsync(userId, cancellationToken);

    private async Task<AuthResponse> IssueTokenAsync(UserAccount user, CancellationToken cancellationToken)
    {
        var token = tokens.Create(user);
        var me = await playerService.GetMeAsync(user.Id, cancellationToken);
        return new AuthResponse(token.Token, token.ExpiresAt, me);
    }

    private static EmailMessage BuildCodeEmail(string email, string code) => new(
        email,
        "Seu código de verificação do DevMania",
        $"""
        Olá, aventureiro!

        Seu código de verificação do DevMania é: {code}

        Ele vale por 15 minutos. Se você não pediu este código, pode ignorar este e-mail.
        """,
        $"""
        <p>Olá, aventureiro!</p>
        <p>Seu código de verificação do DevMania é:</p>
        <p style="font-size:28px;font-weight:bold;letter-spacing:6px">{code}</p>
        <p>Ele vale por 15 minutos. Se você não pediu este código, pode ignorar este e-mail.</p>
        """);
}
