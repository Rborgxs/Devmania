using Microsoft.AspNetCore.Identity;

namespace DevMania.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    public DateTime CreatedAt { get; set; }
}
