using FinanceNow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace FinanceNow.Api.IntegrationTests;

public sealed class FinanceNowApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:FinanceNow", connectionString);
        builder.ConfigureLogging(logging => logging.SetMinimumLevel(LogLevel.Warning));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<FinanceNowDbContext>();
            services.RemoveAll<DbContextOptions<FinanceNowDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<FinanceNowDbContext>>();
            services.AddDbContext<FinanceNowDbContext>(options =>
                options.UseSqlServer(connectionString, sql => sql.UseCompatibilityLevel(150)));
        });
    }
}
