using FinanceNow.Application.Abstractions;
using FinanceNow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceNow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("FinanceNow") ??
            throw new InvalidOperationException(
                "A connection string 'ConnectionStrings:FinanceNow' must be configured.");

        return services.AddFinanceNowInfrastructure(connectionString);
    }

    public static IServiceCollection AddFinanceNowInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<FinanceNowDbContext>(options =>
            options.UseSqlServer(
                connectionString,
                sqlServer => sqlServer.UseCompatibilityLevel(150)));
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        return services;
    }
}
