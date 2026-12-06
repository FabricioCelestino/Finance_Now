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
        services.AddIdentityCore<FinanceNowIdentityUser>(options =>
        {
            options.User.RequireUniqueEmail = true;

            // Registration policy is enforced by the Application using Unicode scalars.
            options.Password.RequiredLength = 1;
            options.Password.RequiredUniqueChars = 0;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
        }).AddEntityFrameworkStores<FinanceNowDbContext>();
        services.AddScoped<IUserRegistrationStore, IdentityUserRegistrationStore>();
        return services;
    }
}
