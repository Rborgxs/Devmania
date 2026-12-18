using System.Security.Claims;
using System.Text;
using DevMania.Application.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace DevMania.Infrastructure.Identity;

/// <summary>Configuração do JWT (seção "Jwt"). A chave vem de user-secrets ou de variável de ambiente.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Chave simétrica (HMAC-SHA256) com pelo menos 32 bytes. Nunca no repositório.</summary>
    public string Key { get; set; } = string.Empty;

    public string Issuer { get; set; } = "devmania-api";
    public string Audience { get; set; } = "devmania-app";

    /// <summary>Validade do token de acesso (Apêndice A.2: 8 horas).</summary>
    public int ExpirationMinutes { get; set; } = 480;

    public SymmetricSecurityKey SigningKey()
    {
        var bytes = Encoding.UTF8.GetBytes(Key);
        if (bytes.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key ausente ou curta demais (mínimo de 32 bytes). Configure com dotnet user-secrets ou a variável Jwt__Key.");
        }

        return new SymmetricSecurityKey(bytes);
    }
}

public sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider) : IJwtTokenService
{
    public AccessToken Create(UserAccount user)
    {
        var settings = options.Value;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(settings.ExpirationMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = new SigningCredentials(settings.SigningKey(), SecurityAlgorithms.HmacSha256),
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.UniqueName, user.UserName),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ])
        };

        return new AccessToken(new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }
}
