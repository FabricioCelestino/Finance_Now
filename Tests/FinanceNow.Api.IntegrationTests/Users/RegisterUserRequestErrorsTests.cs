using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Xunit;

namespace FinanceNow.Api.IntegrationTests.Users;

public sealed class RegisterUserRequestErrorsTests
{
    private const string ConnectionString = "Server=localhost,1;Database=FinanceNowContractTests;Integrated Security=true;Connect Timeout=1";
    private const string PasswordSentinel = "Cadastro!7SenhaReservada";
    private const string ValueSentinel = "SentinelaDados";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{\"senha\":\"Cadastro!7SenhaReservada\",\"primeiroNome\":")]
    [InlineData("{\"senha\":\"Cadastro!7SenhaReservada\",\"privado\":\"SentinelaDados\"}")]
    [InlineData("{\"senha\":\"Cadastro!7SenhaReservada\",\"PrimeiroNome\":\"SentinelaDados\"}")]
    [InlineData("{\"senha\":\"Cadastro!7SenhaReservada\",\"primeiroNome\":{\"valor\":\"SentinelaDados\"}}")]
    public async Task Unreadable_registration_returns_400_problem_details_without_parser_input(string? json)
    {
        using var factory = new FinanceNowApiFactory(ConnectionString);
        using var client = factory.CreateClient();
        using var content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json");
        var cancellationToken = TestContext.Current.CancellationToken;

        using var response = await client.PostAsync("/api/usuarios", content, cancellationToken);

        var problem = await ReadProblemAsync(response, HttpStatusCode.BadRequest, cancellationToken);
        var errors = problem.GetProperty("errors");
        Assert.Single(errors.EnumerateObject());
        Assert.All(errors.GetProperty("body").EnumerateArray(), error =>
            Assert.False(string.IsNullOrWhiteSpace(error.GetString())));
        Assert.NotEmpty(errors.GetProperty("body").EnumerateArray());
    }

    [Theory]
    [InlineData("text/plain")]
    [InlineData("application/vnd.finance-now+json")]
    [InlineData("application/json; charset=iso-8859-1")]
    public async Task Unsupported_registration_media_returns_415_problem_details(string mediaType)
    {
        using var factory = new FinanceNowApiFactory(ConnectionString);
        using var client = factory.CreateClient();
        using var content = new StringContent(PasswordSentinel, Encoding.UTF8);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse(mediaType);
        var cancellationToken = TestContext.Current.CancellationToken;

        using var response = await client.PostAsync("/api/usuarios", content, cancellationToken);

        var problem = await ReadProblemAsync(response, HttpStatusCode.UnsupportedMediaType, cancellationToken);
        Assert.Equal("/problems/unsupported-media-type", problem.GetProperty("type").GetString());
        Assert.Equal("Tipo de mídia incompatível.", problem.GetProperty("title").GetString());
    }

    private static async Task<JsonElement> ReadProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode status,
        CancellationToken cancellationToken)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Null(response.Headers.Location);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        Assert.DoesNotContain(PasswordSentinel, body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(ValueSentinel, body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("JsonException", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("BytePositionInLine", body, StringComparison.OrdinalIgnoreCase);
        using var document = JsonDocument.Parse(body);
        var problem = document.RootElement;
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("type").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
        return problem.Clone();
    }
}
