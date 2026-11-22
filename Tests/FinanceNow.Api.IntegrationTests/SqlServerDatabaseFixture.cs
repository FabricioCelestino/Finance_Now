using FinanceNow.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FinanceNow.Api.IntegrationTests;

[CollectionDefinition("SqlServer", DisableParallelization = true)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerDatabaseFixture>;

public sealed class SqlServerDatabaseFixture : IAsyncLifetime
{
    private readonly string databaseName = $"FinanceNowTests_{Guid.NewGuid():N}";

    public string ConnectionString { get; }

    public SqlServerDatabaseFixture()
    {
        var configured = Environment.GetEnvironmentVariable("ConnectionStrings__FinanceNowTests");
        if (string.IsNullOrWhiteSpace(configured) && !OperatingSystem.IsWindows())
            throw new InvalidOperationException("Configure ConnectionStrings__FinanceNowTests com um SQL Server de teste.");

        var connection = new SqlConnectionStringBuilder(configured ??
            @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true")
        {
            // Never migrate or delete the database supplied by the caller.
            InitialCatalog = databaseName
        };
        ConnectionString = connection.ConnectionString;
    }

    public FinanceNowDbContext CreateContext() => new(new DbContextOptionsBuilder<FinanceNowDbContext>()
        .UseSqlServer(ConnectionString, sql => sql.UseCompatibilityLevel(150)).Options);

    public async ValueTask InitializeAsync() => await MigrateAsync();

    public async Task MigrateAsync()
    {
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public async Task ResetTransactionsAsync()
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        // The table is intentionally absent during the initial test-first gate.
        command.CommandText = "IF OBJECT_ID(N'dbo.FinancialTransactions', N'U') IS NOT NULL DELETE FROM dbo.FinancialTransactions;";
        await command.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        var configuredName = new SqlConnectionStringBuilder(ConnectionString).InitialCatalog;
        if (configuredName != databaseName || !databaseName.StartsWith("FinanceNowTests_", StringComparison.Ordinal))
            throw new InvalidOperationException("A limpeza está restrita ao banco temporário desta fixture.");

        await using var context = CreateContext();
        await context.Database.EnsureDeletedAsync();
    }
}
