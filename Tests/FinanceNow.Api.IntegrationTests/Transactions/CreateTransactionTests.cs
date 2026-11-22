using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FinanceNow.Api.IntegrationTests.Transactions;

[Collection("SqlServer")]
public sealed class CreateTransactionTests(SqlServerDatabaseFixture database)
{
    public static IEnumerable<object[]> ValidTransactions()
    {
        yield return ["receita", 3, "Salário", "5000.00", "2026-11-30"];
        yield return ["despesa", 8, "Alimentação", "85.49", "2026-11-30"];
        yield return ["receita", 1, "Investimentos", "0.01", "2000-02-29"];
        yield return ["despesa", 5, "Saúde", "9999999999999999.99", "9999-12-31"];
        yield return ["receita", 2, "Aluguel", "1", "0001-01-01"];
        yield return ["despesa", 6, "Transporte", "1.2", "2001-01-01"];
    }

    [Theory]
    [MemberData(nameof(ValidTransactions))]
    public async Task Valid_transaction_is_persisted_and_returned_at_Location_with_only_public_fields(
        string type, int categoryId, string categoryDescription, string amount, string dueDate)
    {
        await database.ResetTransactionsAsync();
        using var factory = new FinanceNowApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = $$"""
            {"descricao":"LanÃ§amento de teste","valor":{{amount}},"tipo":"{{type}}","dataVencimento":"{{dueDate}}","categoriaId":{{categoryId}}}
            """;

        using var response = await client.PostAsync("/api/transacoes", new StringContent(request, Encoding.UTF8, "application/json"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.NotNull(response.Headers.Location);
        using var createdDocument = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var created = createdDocument.RootElement;
        var id = created.GetProperty("id").GetInt64();
        Assert.True(id > 0);
        Assert.Equal(
            new[] { "categoria", "dataVencimento", "descricao", "id", "tipo", "valor" },
            created.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.Equal("LanÃ§amento de teste", created.GetProperty("descricao").GetString());
        Assert.Equal(decimal.Parse(amount, CultureInfo.InvariantCulture), created.GetProperty("valor").GetDecimal());
        Assert.Equal(type, created.GetProperty("tipo").GetString());
        Assert.Equal(dueDate, created.GetProperty("dataVencimento").GetString());
        var category = created.GetProperty("categoria");
        Assert.Equal(new[] { "descricao", "id", "tipo" }, category.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.Equal(categoryId, category.GetProperty("id").GetInt32());
        Assert.Equal(categoryDescription, category.GetProperty("descricao").GetString());
        Assert.Equal(type, category.GetProperty("tipo").GetString());

        using var getResponse = await client.GetAsync(response.Headers.Location, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        using var retrievedDocument = JsonDocument.Parse(await getResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.True(JsonElement.DeepEquals(created, retrievedDocument.RootElement));

        await using var context = database.CreateContext();
        var persisted = Assert.Single(await context.FinancialTransactions.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken));
        Assert.Equal(id, persisted.Id);
        Assert.Equal("LanÃ§amento de teste", persisted.Description);
        Assert.Equal(decimal.Parse(amount, CultureInfo.InvariantCulture), persisted.Amount);
        Assert.Equal(DateOnly.ParseExact(dueDate, "yyyy-MM-dd", CultureInfo.InvariantCulture), persisted.DueDate);
        Assert.Equal(categoryId, persisted.CategoryId);
        Assert.Equal(type, persisted.Type.ToString().ToLowerInvariant());
        Assert.Equal(8, await context.Categories.CountAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Unknown_transaction_returns_404_ProblemDetails()
    {
        await database.ResetTransactionsAsync();
        using var factory = new FinanceNowApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/api/transacoes/{long.MaxValue}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(404, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
    }
}
