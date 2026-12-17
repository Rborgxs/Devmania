using DevMania.Application.Abstractions;
using DevMania.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DevMania.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Sobe a API em memória contra o banco <c>devmania_test</c>, recriado do zero pelas migrations
/// a cada execução. Sandbox, e-mail e aleatoriedade são falsos: os testes nunca chamam o Piston
/// nem um servidor SMTP de verdade.
/// </summary>
public sealed class DevManiaApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string FixedEmailCode = "246810";

    /// <summary>E-mail com permissão de admin (Admin:Emails) nos testes.</summary>
    public const string AdminEmail = "admin-teste@devmania.test";

    public CapturingEmailSender Emails { get; } = new();
    public FakeSandboxClient Sandbox { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.UseSetting("ConnectionStrings:DefaultConnection", TestDatabase.ConnectionString ?? "server=localhost;database=devmania_test");
        builder.UseSetting("Jwt:Key", "chave-de-teste-com-mais-de-32-bytes-0123456789");
        builder.UseSetting("RateLimiting:Enabled", "false");
        builder.UseSetting("Admin:Emails:0", AdminEmail);
        // O sandbox é trocado por um falso; "Piston" só evita o executor local, recusado fora do Development.
        builder.UseSetting("Sandbox:Provider", "Piston");
        builder.UseSetting("Sandbox:BaseUrl", "http://sandbox.invalid");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ISandboxClient>();
            services.AddSingleton<ISandboxClient>(Sandbox);
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
            services.RemoveAll<IRandomSource>();
            services.AddSingleton<IRandomSource>(new FixedRandomSource(FixedEmailCode));
        });
    }

    public async Task InitializeAsync()
    {
        if (TestDatabase.ConnectionString is null)
        {
            return;
        }

        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DevManiaDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync() => await base.DisposeAsync();
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<DevManiaApiFactory>
{
    public const string Name = "api";
}
