using Microsoft.Extensions.Configuration;
using MySql.Data.MySqlClient;

namespace DevMania.Api.IntegrationTests.Infrastructure;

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
