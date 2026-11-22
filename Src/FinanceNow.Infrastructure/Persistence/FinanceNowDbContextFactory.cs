using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FinanceNow.Infrastructure.Persistence;

public sealed class FinanceNowDbContextFactory : IDesignTimeDbContextFactory<FinanceNowDbContext>
{
    public FinanceNowDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__FinanceNow");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Configure ConnectionStrings__FinanceNow antes de executar comandos do EF Core.");

        var options = new DbContextOptionsBuilder<FinanceNowDbContext>()
            .UseSqlServer(connectionString, sqlServer => sqlServer.UseCompatibilityLevel(150))
            .Options;

        return new FinanceNowDbContext(options);
    }
}
