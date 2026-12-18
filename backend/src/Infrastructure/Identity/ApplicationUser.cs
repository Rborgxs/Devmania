using Microsoft.AspNetCore.Identity;

namespace DevMania.Infrastructure.Identity;

/// <summary>Usuário do ASP.NET Identity (tabela Users). O perfil de jogo fica em PlayerProfiles.</summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public DateTime CreatedAt { get; set; }
}
