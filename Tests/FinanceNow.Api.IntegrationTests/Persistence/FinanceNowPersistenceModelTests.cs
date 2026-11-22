using System.Data;
using Microsoft.Data.SqlClient;
using Xunit;

namespace FinanceNow.Api.IntegrationTests.Persistence;

[Collection("SqlServer")]
public sealed class FinanceNowPersistenceModelTests(SqlServerDatabaseFixture database)
{
    [Fact]
    public async Task CategoryTypeRestriction()
    {
        await using var connection = await OpenAsync();
        Assert.True(await TableExistsAsync(connection, "Categories"), "A migration deve criar Categories.");

        var error = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(connection,
            "INSERT INTO dbo.Categories (Description, Type) VALUES (N'Inválida', N'Outro');"));
        Assert.Equal(547, error.Number);

        try
        {
            await ExecuteAsync(connection,
                "INSERT INTO dbo.Categories (Description, Type) VALUES (N'Teste de unicidade', N'Receita');");
            var duplicate = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(connection,
                "INSERT INTO dbo.Categories (Description, Type) VALUES (N'Teste de unicidade', N'Receita');"));
            Assert.Contains(duplicate.Number, new[] { 2601, 2627 });
        }
        finally
        {
            await ExecuteAsync(connection,
                "DELETE FROM dbo.Categories WHERE Description = N'Teste de unicidade';");
        }
    }

    [Fact]
    public async Task DefaultCategoriesSeedAndIdempotence()
    {
        await database.MigrateAsync();
        await database.MigrateAsync();
        await using var connection = await OpenAsync();
        Assert.True(await TableExistsAsync(connection, "Categories"), "A migration deve criar Categories.");
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Description, Type FROM dbo.Categories ORDER BY Id";
        await using var rows = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var actual = new List<(int, string, string)>();
        while (await rows.ReadAsync(TestContext.Current.CancellationToken))
            actual.Add((rows.GetInt32(0), rows.GetString(1), rows.GetString(2)));

        Assert.Equal(new (int, string, string)[]
        {
            (1, "Investimentos", "Receita"), (2, "Aluguel", "Receita"),
            (3, "Salário", "Receita"), (4, "Extras", "Receita"),
            (5, "Saúde", "Despesa"), (6, "Transporte", "Despesa"),
            (7, "Educação", "Despesa"), (8, "Alimentação", "Despesa")
        }, actual);
    }

    [Fact]
    public async Task FinancialTransactionAmountMapping()
    {
        await database.ResetTransactionsAsync();
        await using var connection = await OpenAsync();
        Assert.True(await TableExistsAsync(connection, "FinancialTransactions"), "A migration deve criar FinancialTransactions.");
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT c.name, TYPE_NAME(c.user_type_id), c.precision, c.scale, c.is_nullable, c.max_length
                FROM sys.columns c WHERE c.object_id = OBJECT_ID(N'dbo.FinancialTransactions')
                """;
            await using var rows = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
            var columns = new Dictionary<string, (string Type, byte Precision, byte Scale, bool Nullable, short Length)>();
            while (await rows.ReadAsync(TestContext.Current.CancellationToken))
                columns.Add(rows.GetString(0), (rows.GetString(1), rows.GetByte(2), rows.GetByte(3), rows.GetBoolean(4), rows.GetInt16(5)));
            Assert.Equal(("decimal", (byte)18, (byte)2, false, (short)9), columns["Amount"]);
            Assert.Equal("bigint", columns["Id"].Type);
            Assert.Equal("date", columns["DueDate"].Type);
            Assert.Equal("nvarchar", columns["Description"].Type);
            Assert.Equal(-1, columns["Description"].Length);
            Assert.All(columns.Values, column => Assert.False(column.Nullable));
        }

        foreach (var amount in new[] { "0", "-0.01" })
        {
            var error = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(connection,
                $"INSERT INTO dbo.FinancialTransactions (Description,Amount,DueDate,Type,CategoryId) VALUES (N'Teste',{amount},'2026-11-13',N'Receita',3);"));
            Assert.Equal(547, error.Number);
        }
        var overflow = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(connection,
            "INSERT INTO dbo.FinancialTransactions (Description,Amount,DueDate,Type,CategoryId) VALUES (N'Teste',10000000000000000.00,'2026-11-13',N'Receita',3);"));
        Assert.Equal(8115, overflow.Number);

        var invalidType = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(connection,
            "INSERT INTO dbo.FinancialTransactions (Description,Amount,DueDate,Type,CategoryId) VALUES (N'Teste',1,'2026-11-13',N'Outro',3);"));
        Assert.Equal(547, invalidType.Number);

        var missingCategory = await Assert.ThrowsAsync<SqlException>(() => ExecuteAsync(connection,
            "INSERT INTO dbo.FinancialTransactions (Description,Amount,DueDate,Type,CategoryId) VALUES (N'Teste',1,'2026-11-13',N'Receita',999999);"));
        Assert.Equal(547, missingCategory.Number);

        await ExecuteAsync(connection,
            "INSERT INTO dbo.FinancialTransactions (Description,Amount,DueDate,Type,CategoryId) VALUES (N'Teto',9999999999999999.99,'0001-01-01',N'Receita',3);");
        await using var maximum = connection.CreateCommand();
        maximum.CommandText = "SELECT Amount FROM dbo.FinancialTransactions WHERE Description = N'Teto'";
        Assert.Equal(9999999999999999.99m, (decimal)(await maximum.ExecuteScalarAsync(TestContext.Current.CancellationToken))!);
    }

    [Fact]
    public async Task NoUserOwnership()
    {
        await using var connection = await OpenAsync();
        Assert.True(await TableExistsAsync(connection, "FinancialTransactions"));
        Assert.True(await TableExistsAsync(connection, "Categories"));
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT t.name + '.' + c.name FROM sys.tables t
            JOIN sys.columns c ON c.object_id = t.object_id
            WHERE t.name IN ('Categories', 'FinancialTransactions') ORDER BY t.name, c.name
            """;
        await using var rows = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var columns = new List<string>();
        while (await rows.ReadAsync(TestContext.Current.CancellationToken)) columns.Add(rows.GetString(0));
        Assert.Equal(new[]
        {
            "Categories.Description", "Categories.Id", "Categories.Type",
            "FinancialTransactions.Amount", "FinancialTransactions.CategoryId", "FinancialTransactions.Description",
            "FinancialTransactions.DueDate", "FinancialTransactions.Id", "FinancialTransactions.Type"
        }, columns);
        await rows.DisposeAsync();
        command.CommandText = """
            SELECT OBJECT_NAME(parent_object_id) + '->' + OBJECT_NAME(referenced_object_id)
            FROM sys.foreign_keys WHERE parent_object_id IN
                (OBJECT_ID(N'dbo.Categories'), OBJECT_ID(N'dbo.FinancialTransactions'))
            """;
        await using var foreignKeys = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        Assert.True(await foreignKeys.ReadAsync(TestContext.Current.CancellationToken));
        Assert.Equal("FinancialTransactions->Categories", foreignKeys.GetString(0));
        Assert.False(await foreignKeys.ReadAsync(TestContext.Current.CancellationToken));
    }

    private async Task<SqlConnection> OpenAsync()
    {
        var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        return connection;
    }

    private static async Task<bool> TableExistsAsync(SqlConnection connection, string table)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sys.tables WHERE name = @table";
        command.Parameters.Add("@table", SqlDbType.NVarChar, 128).Value = table;
        return (int)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))! == 1;
    }

    private static async Task ExecuteAsync(SqlConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
