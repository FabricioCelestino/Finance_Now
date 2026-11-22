using System.Net;
using System.Text;
using System.Text.Json;
using FinanceNow.Application.Abstractions;
using FinanceNow.Domain.Categories;
using FinanceNow.Domain.Transactions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace FinanceNow.Api.IntegrationTests.Errors;

[Collection("SqlServer")]
public sealed class UnexpectedErrorTests(SqlServerDatabaseFixture database)
{
    private const string SensitiveDescription = "PrivateSalaryDescription-7319";
    private const string SensitiveError = "INSERT INTO FinancialTransactions; Password=SuperSecret-2841; Server=InternalSqlHost; SensitiveToken=abc-4729";

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task Persistence_failure_returns_generic_500_without_internal_or_sensitive_details(string environment)
    {
        await database.ResetTransactionsAsync();
        var failingRepository = new ThrowingTransactionRepository();
        using var baseFactory = new FinanceNowApiFactory(database.ConnectionString);
        using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ITransactionRepository>();
                services.AddScoped<ITransactionRepository>(_ => failingRepository);
            });
        });
        using var client = factory.CreateClient();
        var request = $$"""
            {"descricao":"{{SensitiveDescription}}","valor":1500.50,"tipo":"receita","dataVencimento":"2026-11-30","categoriaId":3}
            """;

        using var response = await client.PostAsync("/api/transacoes", new StringContent(request, Encoding.UTF8, "application/json"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(1, failingRepository.AddCalls);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Null(response.Headers.Location);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(body);
        var problem = document.RootElement;
        Assert.Equal(500, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
        foreach (var secret in new[]
        {
            SensitiveDescription, SensitiveError, "INSERT INTO", "FinancialTransactions", "Password", "SuperSecret-2841",
            "InternalSqlHost", "SensitiveToken", "abc-4729", "InvalidOperationException", "ThrowingTransactionRepository",
            "stackTrace", "exception", "FinanceNow.", "1500.50"
        })
            Assert.DoesNotContain(secret, body, StringComparison.OrdinalIgnoreCase);

        await using var context = database.CreateContext();
        Assert.Equal(0, await context.FinancialTransactions.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(8, await context.Categories.CountAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Transaction_query_failure_returns_generic_500_without_internal_details()
    {
        await database.ResetTransactionsAsync();
        using var baseFactory = new FinanceNowApiFactory(database.ConnectionString);
        using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ITransactionRepository>();
            services.AddScoped<ITransactionRepository, ThrowingTransactionRepository>();
        }));
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/transacoes/1", TestContext.Current.CancellationToken);

        await AssertSafeServerError(response);
    }

    [Fact]
    public async Task Category_query_failure_returns_generic_500_without_internal_details()
    {
        await database.ResetTransactionsAsync();
        using var baseFactory = new FinanceNowApiFactory(database.ConnectionString);
        using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ICategoryRepository>();
            services.AddScoped<ICategoryRepository, ThrowingCategoryRepository>();
        }));
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/categorias", TestContext.Current.CancellationToken);

        await AssertSafeServerError(response);
    }

    private static async Task AssertSafeServerError(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(body);
        Assert.Equal(500, document.RootElement.GetProperty("status").GetInt32());
        foreach (var secret in new[]
        {
            SensitiveError, "INSERT INTO", "Password", "SuperSecret-2841", "InternalSqlHost",
            "SensitiveToken", "InvalidOperationException", "Throwing"
        })
            Assert.DoesNotContain(secret, body, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class ThrowingTransactionRepository : ITransactionRepository
    {
        public int AddCalls { get; private set; }

        public Task AddAsync(FinancialTransaction transaction, CancellationToken cancellationToken = default)
        {
            AddCalls++;
            throw new InvalidOperationException(SensitiveError);
        }

        public Task<FinancialTransaction?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(SensitiveError);
    }

    private sealed class ThrowingCategoryRepository : ICategoryRepository
    {
        public Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(SensitiveError);

        public Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(SensitiveError);
    }
}
