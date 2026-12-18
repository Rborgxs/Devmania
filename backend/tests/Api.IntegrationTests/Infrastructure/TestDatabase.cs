using Microsoft.Extensions.Configuration;
using MySql.Data.MySqlClient;

namespace DevMania.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Descobre a connection string do banco de teste, sempre no banco <c>devmania_test</c>:
/// 1. variável de ambiente <c>DEVMANIA_TEST_CONNECTION</c> (usada no GitHub Actions);
/// 2. senão, a connection string do desenvolvimento guardada nos user-secrets da Api,
///    trocando só o nome do banco.
/// Sem nenhuma das duas, os testes de integração são pulados.
/// </summary>
public static class TestDatabase
{
    public const string DatabaseName = "devmania_test";

    public static string? ConnectionString { get; } = Resolve();

    public static string SkipReason =>
        "Sem banco de teste: defina DEVMANIA_TEST_CONNECTION ou ConnectionStrings:DefaultConnection nos user-secrets da Api.";

    private static string? Resolve()
    {
        var raw = Environment.GetEnvironmentVariable("DEVMANIA_TEST_CONNECTION");

        if (string.IsNullOrWhiteSpace(raw))
        {
            var secrets = new ConfigurationBuilder().AddUserSecrets<Program>(optional: true).Build();
            raw = secrets.GetConnectionString("DefaultConnection");
        }

        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var builder = new MySqlConnectionStringBuilder(raw) { Database = DatabaseName };
        return builder.ConnectionString;
    }
}

/// <summary>[Fact] que é pulado quando não há banco de teste configurado.</summary>
public sealed class MySqlFactAttribute : FactAttribute
{
    public MySqlFactAttribute()
    {
        if (TestDatabase.ConnectionString is null)
        {
            Skip = TestDatabase.SkipReason;
        }
    }
}
