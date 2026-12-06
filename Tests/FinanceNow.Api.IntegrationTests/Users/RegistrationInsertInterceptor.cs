using System.Data.Common;
using FinanceNow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FinanceNow.Api.IntegrationTests.Users;

internal abstract class RegistrationInsertInterceptor : DbCommandInterceptor
{
    internal void Attach(IWebHostBuilder builder, string connectionString)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<FinanceNowDbContext>();
            services.RemoveAll<DbContextOptions<FinanceNowDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<FinanceNowDbContext>>();
            services.AddDbContext<FinanceNowDbContext>(options =>
                options.UseSqlServer(connectionString, sql => sql.UseCompatibilityLevel(150)).AddInterceptors(this));
        });
    }

    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        if (InsertsAccount(command))
            await BeforeInsertAsync(cancellationToken);
        return result;
    }

    public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (InsertsAccount(command))
            await BeforeInsertAsync(cancellationToken);
        return result;
    }

    protected abstract Task BeforeInsertAsync(CancellationToken cancellationToken);

    private static bool InsertsAccount(DbCommand command) =>
        command.CommandText.Contains("INSERT INTO", StringComparison.OrdinalIgnoreCase) &&
        command.CommandText.Contains("[AspNetUsers]", StringComparison.OrdinalIgnoreCase);
}
