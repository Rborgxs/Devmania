using System.ComponentModel.DataAnnotations;

namespace DevMania.Application.Dtos;

public sealed record SendEmailCodeRequest
{
    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    [MaxLength(254, ErrorMessage = "E-mail muito longo.")]
    public string Email { get; init; } = string.Empty;
}

public sealed record VerifyEmailCodeRequest
{
    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe o código.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "O código tem 6 dígitos.")]
    public string Code { get; init; } = string.Empty;
}

public sealed record RegisterRequest
{
    [Required(ErrorMessage = "Informe o e-mail.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    [MaxLength(254, ErrorMessage = "E-mail muito longo.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe o código.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "O código tem 6 dígitos.")]
    public string Code { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe a senha.")]
    [MinLength(8, ErrorMessage = "A senha precisa ter pelo menos 8 caracteres.")]
    [MaxLength(128, ErrorMessage = "A senha pode ter no máximo 128 caracteres.")]
    public string Password { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe o nome de usuário.")]
    [RegularExpression(@"^[a-zA-Z0-9_.-]{3,20}$", ErrorMessage = "O nome de usuário tem de 3 a 20 caracteres: letras sem acento, números, ponto, hífen ou sublinhado.")]
    public string UserName { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe o nome de exibição.")]
    [MaxLength(40, ErrorMessage = "O nome de exibição pode ter no máximo 40 caracteres.")]
    public string DisplayName { get; init; } = string.Empty;

    public int? MasterId { get; init; }
}

public sealed record LoginRequest
{
    [Required(ErrorMessage = "Informe o e-mail ou o nome de usuário.")]
    public string Login { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe a senha.")]
    public string Password { get; init; } = string.Empty;
}

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAt, PlayerMeResponse Player);

public sealed record UserNameAvailabilityResponse(string UserName, bool Available, string? Message);

public sealed record ChangePasswordRequest
{
    [Required(ErrorMessage = "Informe a senha atual.")]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required(ErrorMessage = "Informe a nova senha.")]
    public string NewPassword { get; init; } = string.Empty;
}
