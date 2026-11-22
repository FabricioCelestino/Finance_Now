using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FinanceNow.Api.IntegrationTests.Categories;

[Collection("SqlServer")]
public sealed class ListCategoriesTests(SqlServerDatabaseFixture database)
{
    private static readonly (int Id, string Description, string Type)[] Expected =
    [
        (1, "Investimentos", "receita"),
        (2, "Aluguel", "receita"),
        (3, "Salário", "receita"),
        (4, "Extras", "receita"),
        (5, "Saúde", "despesa"),
        (6, "Transporte", "despesa"),
        (7, "Educação", "despesa"),
        (8, "Alimentação", "despesa")
    ];

    [Fact]
    public async Task First_registration_has_exactly_eight_shared_categories_without_duplicate_initialization()
    {
        await database.ResetTransactionsAsync();
        using var firstFactory = new FinanceNowApiFactory(database.ConnectionString);
        using var firstClient = firstFactory.CreateClient();

        using var firstResponse = await firstClient.GetAsync("/api/categorias", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal("application/json", firstResponse.Content.Headers.ContentType?.MediaType);
        using var firstDocument = JsonDocument.Parse(await firstResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        AssertCatalog(firstDocument.RootElement);

        await database.MigrateAsync();
        await database.MigrateAsync();
        using var secondFactory = new FinanceNowApiFactory(database.ConnectionString);
        using var secondClient = secondFactory.CreateClient();
        using var secondResponse = await secondClient.GetAsync("/api/categorias", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        using var secondDocument = JsonDocument.Parse(await secondResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        AssertCatalog(secondDocument.RootElement);
        Assert.True(JsonElement.DeepEquals(firstDocument.RootElement, secondDocument.RootElement));

        await using var context = database.CreateContext();
        var persisted = await context.Categories.AsNoTracking().OrderBy(category => category.Id).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(Expected, persisted.Select(category => (category.Id, category.Description, category.Type.ToString().ToLowerInvariant())).ToArray());
        Assert.Equal(0, await context.FinancialTransactions.CountAsync(TestContext.Current.CancellationToken));
    }

    private static void AssertCatalog(JsonElement catalog)
    {
        Assert.Equal(JsonValueKind.Array, catalog.ValueKind);
        Assert.Equal(Expected.Length, catalog.GetArrayLength());
        for (var index = 0; index < Expected.Length; index++)
        {
            var category = catalog[index];
            Assert.Equal(new[] { "descricao", "id", "tipo" }, category.EnumerateObject().Select(property => property.Name).Order().ToArray());
            Assert.Equal(Expected[index].Id, category.GetProperty("id").GetInt32());
            Assert.Equal(Expected[index].Description, category.GetProperty("descricao").GetString());
            Assert.Equal(Expected[index].Type, category.GetProperty("tipo").GetString());
        }
    }
}
