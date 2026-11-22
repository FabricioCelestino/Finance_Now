using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FinanceNow.Api.IntegrationTests.Transactions;

[Collection("SqlServer")]
public sealed class CreateTransactionValidationTests(SqlServerDatabaseFixture database)
{
    private const string ValidRequest = """
        {"descricao":"Salário","valor":2500.50,"tipo":"receita","dataVencimento":"2026-11-30","categoriaId":3}
        """;

    public static IEnumerable<object[]> InvalidRequests()
    {
        foreach (var field in new[] { "descricao", "valor", "tipo", "dataVencimento", "categoriaId" })
        {
            var missing = JsonNode.Parse(ValidRequest)!.AsObject();
            missing.Remove(field);
            yield return [$"{field} missing", missing.ToJsonString()];
            yield return [$"{field} null", ReplaceField(field, "null")];
        }

        foreach (var description in new[] { "\"\"", "\"   \"", "\"\\t\\n\"", "123" })
            yield return [$"invalid description {description}", ReplaceField("descricao", description)];

        foreach (var amount in new[]
        {
            "0", "-0.01", "-100", "10000000000000000.00", "79228162514264337593543950336",
            "0.001", "1.239", "1.230", "0.0001", "\"abc\"", "\"1.23\"", "true", "{}"
        })
            yield return [$"invalid amount {amount}", ReplaceField("valor", amount)];

        foreach (var date in new[]
        {
            "\"\"", "\"   \"", "\"2026-11-00\"", "\"2026-11-31\"", "\"2026-13-01\"",
            "\"2026-00-01\"", "\"0000-01-01\"", "\"10000-01-01\"", "\"2026-02-29\"",
            "\"1900-02-29\"", "\"2026-04-31\"", "\"30/11/2026\"", "\"2026-1-1\"",
            "\"2026-11-30T00:00:00Z\"", "123"
        })
            yield return [$"invalid date {date}", ReplaceField("dataVencimento", date)];

        foreach (var type in new[] { "\"\"", "\"   \"", "\"transferencia\"", "\"Receita\"", "\"1\"", "1", "0", "999", "true" })
            yield return [$"invalid type {type}", ReplaceField("tipo", type)];

        foreach (var category in new[] { "\"\"", "\"   \"", "\"abc\"", "\"3\"", "0", "-1", "2147483647", "2147483648", "1.5", "true", "5" })
            yield return [$"invalid category {category}", ReplaceField("categoriaId", category)];

        yield return ["unknown request property", ValidRequest.Replace("\"categoriaId\":3", "\"categoriaId\":3,\"userId\":42")];
        yield return ["unknown currency property", ValidRequest.Replace("\"categoriaId\":3", "\"categoriaId\":3,\"moeda\":\"USD\"")];
        yield return ["empty request object", "{}"];
        yield return ["null request", "null"];
        yield return ["malformed JSON", "{\"descricao\":"];
    }

    [Theory]
    [MemberData(nameof(InvalidRequests))]
    public async Task Invalid_request_returns_400_ProblemDetails_and_leaves_no_partial_write(string scenario, string request)
    {
        Assert.False(string.IsNullOrWhiteSpace(scenario));
        await database.ResetTransactionsAsync();
        using var factory = new FinanceNowApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.PostAsync("/api/transacoes", new StringContent(request, Encoding.UTF8, "application/json"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Null(response.Headers.Location);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var problem = document.RootElement;
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
        Assert.True(problem.TryGetProperty("errors", out var errors));
        Assert.NotEmpty(errors.EnumerateObject());
        Assert.All(errors.EnumerateObject(), error =>
        {
            Assert.Equal(JsonValueKind.Array, error.Value.ValueKind);
            Assert.NotEmpty(error.Value.EnumerateArray());
        });

        await using var context = database.CreateContext();
        Assert.Equal(0, await context.FinancialTransactions.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(8, await context.Categories.CountAsync(TestContext.Current.CancellationToken));
    }

    private static string ReplaceField(string name, string rawJson)
    {
        // Preserve the lexical number, especially 1.230, so precision is tested before rounding.
        using var original = JsonDocument.Parse(ValidRequest);
        return "{" + string.Join(",", original.RootElement.EnumerateObject().Select(property =>
            JsonSerializer.Serialize(property.Name) + ":" + (property.Name == name ? rawJson : property.Value.GetRawText()))) + "}";
    }
}
