using FinanceNow.Domain.Transactions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace FinanceNow.Api.IntegrationTests.Persistence;

[Collection("SqlServer")]
public sealed class UserRegistrationMigrationTests
{
    [Fact]
    public async Task Applying_all_migrations_to_an_empty_database_creates_the_identity_schema()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var database = new SqlServerDatabaseFixture();
        await using var context = database.CreateContext();
        await context.Database.MigrateAsync(cancellationToken);

        await AssertIdentitySchemaAsync(database, cancellationToken);
        Assert.Equal(8, await context.Categories.CountAsync(cancellationToken));
    }

    [Fact]
    public async Task Upgrading_from_the_initial_migration_preserves_existing_data()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var database = new SqlServerDatabaseFixture();
        long originalId;
        await using (var originalContext = database.CreateContext())
        {
            await originalContext.GetService<IMigrator>()
                .MigrateAsync("20261114015906_InitialCreate", cancellationToken);
            var category = await originalContext.Categories.SingleAsync(item => item.Id == 3, cancellationToken);
            var original = new FinancialTransaction("Registro anterior à migração", 135.25m,
                new DateOnly(2026, 11, 23), TransactionType.Receita, category);
            originalContext.FinancialTransactions.Add(original);
            await originalContext.SaveChangesAsync(cancellationToken);
            originalId = original.Id;
        }

        await using var upgradedContext = database.CreateContext();
        await upgradedContext.Database.MigrateAsync(cancellationToken);

        await AssertIdentitySchemaAsync(database, cancellationToken);
        Assert.Equal(8, await upgradedContext.Categories.CountAsync(cancellationToken));
        var transaction = await upgradedContext.FinancialTransactions
            .Include(item => item.Category)
            .SingleAsync(item => item.Id == originalId, cancellationToken);
        Assert.Equal("Registro anterior à migração", transaction.Description);
        Assert.Equal(135.25m, transaction.Amount);
        Assert.Equal(new DateOnly(2026, 11, 23), transaction.DueDate);
        Assert.Equal(TransactionType.Receita, transaction.Type);
        Assert.Equal(3, transaction.CategoryId);
        Assert.Equal("Salário", transaction.Category.Description);
    }

    private static async Task AssertIdentitySchemaAsync(
        SqlServerDatabaseFixture database, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT c.name, TYPE_NAME(c.user_type_id), c.max_length, c.is_nullable, c.collation_name
            FROM sys.columns AS c WHERE c.object_id = OBJECT_ID(N'dbo.AspNetUsers')
            """;
        var columns = new Dictionary<string, Column>();
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                columns.Add(reader.GetString(0), new Column(reader.GetString(1), reader.GetInt16(2),
                    reader.GetBoolean(3), reader.IsDBNull(4) ? null : reader.GetString(4)));
            }
        }

        Assert.Equal("uniqueidentifier", columns["Id"].Type);
        Assert.Equal(new Column("nvarchar", 120, false, columns["FirstName"].Collation), columns["FirstName"]);
        Assert.Equal(new Column("nvarchar", 120, false, columns["LastName"].Collation), columns["LastName"]);
        Assert.False(columns["PhoneNumber"].Nullable);
        Assert.Equal(columns["PhoneNumber"].Type == "nvarchar" ? 28 : 14, columns["PhoneNumber"].MaxBytes);
        Assert.Equal("nvarchar", columns["Email"].Type);
        Assert.False(columns["Email"].Nullable);
        Assert.True(columns["Email"].MaxBytes == -1 || columns["Email"].MaxBytes >= 200);
        var normalizedEmail = columns["NormalizedEmail"];
        Assert.Equal("nvarchar", normalizedEmail.Type);
        Assert.Equal(512, normalizedEmail.MaxBytes);
        Assert.False(normalizedEmail.Nullable);
        Assert.Contains("_BIN", normalizedEmail.Collation, StringComparison.OrdinalIgnoreCase);

        command.CommandText = """
            SELECT i.is_primary_key, i.is_unique, i.has_filter, c.name
            FROM sys.indexes AS i
            JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE i.object_id = OBJECT_ID(N'dbo.AspNetUsers')
              AND ic.key_ordinal > 0 AND (i.is_primary_key = 1 OR i.name = N'UX_AspNetUsers_NormalizedEmail')
            """;
        await using var indexes = await command.ExecuteReaderAsync(cancellationToken);
        var keys = new List<(bool Primary, bool Unique, bool Filtered, string Column)>();
        while (await indexes.ReadAsync(cancellationToken))
            keys.Add((indexes.GetBoolean(0), indexes.GetBoolean(1), indexes.GetBoolean(2), indexes.GetString(3)));
        Assert.Contains((true, true, false, "Id"), keys);
        Assert.Contains((false, true, false, "NormalizedEmail"), keys);
    }

    private sealed record Column(string Type, short MaxBytes, bool Nullable, string? Collation);
}
