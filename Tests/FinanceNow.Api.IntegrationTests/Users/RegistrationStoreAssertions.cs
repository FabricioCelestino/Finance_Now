using System.Data;
using Microsoft.Data.SqlClient;
using Xunit;

namespace FinanceNow.Api.IntegrationTests.Users;

internal static class RegistrationStoreAssertions
{
    internal sealed record StoredAccount(string FirstName, string LastName, string PhoneNumber, string Email, string PasswordHash);

    internal static async Task<StoredAccount> ReadAsync(
        SqlServerDatabaseFixture database, Guid id, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT FirstName, LastName, PhoneNumber, Email, PasswordHash
            FROM dbo.AspNetUsers WHERE Id = @id
            """;
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        Assert.True(await reader.ReadAsync(cancellationToken), "A conta criada deve ser encontrada pelo id retornado.");
        var row = new StoredAccount(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4));
        Assert.False(await reader.ReadAsync(cancellationToken));
        return row;
    }
}
