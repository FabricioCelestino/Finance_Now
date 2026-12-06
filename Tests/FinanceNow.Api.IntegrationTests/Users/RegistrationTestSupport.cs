using System.Net.Http.Json;
using Microsoft.Data.SqlClient;

namespace FinanceNow.Api.IntegrationTests.Users;

internal static class RegistrationTestSupport
{
    public static Dictionary<string, string?> ValidPayload(string? email = null) => new()
    {
        ["primeiroNome"] = "Marina",
        ["sobrenome"] = "Costa",
        ["telefoneCelular"] = "+5511987654321",
        ["email"] = email ?? $"user-{Guid.NewGuid():N}@example.com",
        ["senha"] = "Vento!2026Cacto#7"
    };

    public static Task<HttpResponseMessage> PostAsync(
        HttpClient client,
        IDictionary<string, string?> payload,
        CancellationToken cancellationToken = default) =>
        client.PostAsJsonAsync("/api/usuarios", payload, cancellationToken);

    public static async Task<int> CountAsync(
        SqlServerDatabaseFixture database,
        string? normalizedEmail = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            IF OBJECT_ID(N'dbo.AspNetUsers', N'U') IS NULL
                SELECT 0;
            ELSE
                SELECT COUNT(*) FROM dbo.AspNetUsers
                WHERE @normalizedEmail IS NULL OR NormalizedEmail = @normalizedEmail;
            """;
        command.Parameters.Add("@normalizedEmail", System.Data.SqlDbType.NVarChar, 256)
            .Value = (object?)normalizedEmail ?? DBNull.Value;
        return (int)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
