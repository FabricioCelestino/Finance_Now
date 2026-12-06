using System.Net;
using System.Text.Json;
using Xunit;

namespace FinanceNow.Api.IntegrationTests.Users;

[Collection("SqlServer")]
public sealed class RegisterUserValidationTests(SqlServerDatabaseFixture database)
{
    public static TheoryData<string, bool, string?, string> InvalidFields()
    {
        var cases = new TheoryData<string, bool, string?, string>();
        foreach (var field in new[] { "primeiroNome", "sobrenome", "telefoneCelular", "email", "senha" })
        {
            cases.Add(field, true, null, "obrigat");
            cases.Add(field, false, null, "obrigat");
            cases.Add(field, false, "", "obrigat");
            cases.Add(field, false, " \t ", "obrigat");
        }

        foreach (var field in new[] { "primeiroNome", "sobrenome" })
        {
            cases.Add(field, false, new string('Á', 31), "30");
            foreach (var value in new[] { "Álva1", "Álva-Rosa", "D'Ávila", "Álva Rosa" })
                cases.Add(field, false, value, "letras");
        }

        foreach (var value in new[]
        {
            "+1151987654321", "11987654321", "+55987654321", "+5500987654321", "+5511",
            "+551198765432", "+55119876543210", "+55119876A4321", "+5511387654321", "+5511700123456"
        })
            cases.Add("telefoneCelular", false, value, "celular");

        cases.Add("email", false, new string('a', 39) + "@example.com", "50");
        foreach (var value in new[]
        {
            "teste pessoa@example.com", "teste\tpessoa@example.com", "@example.com", "teste@", "teste@a@example.com",
            ".teste@example.com", "teste.@example.com", "teste..pessoa@example.com",
            "teste@example..com", "teste@-example.com", "teste@example-.com", "teste@example"
        })
            cases.Add("email", false, value, "e-mail");

        cases.Add("senha", false, "Brisa!7CactoSo", "15");
        cases.Add("senha", false, "Brisa!7" + new string('x', 19), "25");
        cases.Add("senha", false, "brisa!2026ventox", "maiúscul");
        cases.Add("senha", false, "BRISA!2026VENTOX", "minúscul");
        cases.Add("senha", false, "Brisa!VentoxSol", "algarismo");
        cases.Add("senha", false, "Brisa2026Ventox", "especial");
        cases.Add("senha", false, "12345!67890#1234", "letra");
        cases.Add("senha", false, "Brisa!2026 Vento", "espaço");
        cases.Add("senha", false, "Brisa!2026JOAOx", "nome");
        cases.Add("senha", false, "Brisa!2026AVILAx", "nome");
        return cases;
    }

    [Theory]
    [MemberData(nameof(InvalidFields))]
    public async Task Breaking_one_rule_rejects_without_persisting_then_corrected_request_creates_account(
        string field,
        bool omitField,
        string? invalidValue,
        string ruleHint)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new FinanceNowApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var valid = RegistrationTestSupport.ValidPayload();
        valid["primeiroNome"] = "João";
        valid["sobrenome"] = "Ávila";
        var invalid = new Dictionary<string, string?>(valid);
        if (omitField)
            invalid.Remove(field);
        else
            invalid[field] = invalidValue;
        var initialCount = await RegistrationTestSupport.CountAsync(database, cancellationToken: cancellationToken);

        using var rejected = await RegistrationTestSupport.PostAsync(client, invalid, cancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
        Assert.Null(rejected.Headers.Location);
        using var document = JsonDocument.Parse(await rejected.Content.ReadAsStringAsync(cancellationToken));
        var problem = document.RootElement;
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("type").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
        var errors = problem.GetProperty("errors");
        Assert.Single(errors.EnumerateObject());
        Assert.Contains(errors.GetProperty(field).EnumerateArray(), message =>
            message.GetString()?.Contains(ruleHint, StringComparison.OrdinalIgnoreCase) == true);
        var privateValues = invalid.Values.Where(value => !string.IsNullOrWhiteSpace(value)).Cast<string>();
        AssertNoInputValues(problem, privateValues);
        Assert.Equal(initialCount, await RegistrationTestSupport.CountAsync(database, cancellationToken: cancellationToken));

        using var corrected = await RegistrationTestSupport.PostAsync(client, valid, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, corrected.StatusCode);
        Assert.Equal(initialCount + 1, await RegistrationTestSupport.CountAsync(database, cancellationToken: cancellationToken));
    }

    public static TheoryData<string, string> ValidBoundaries() => new()
    {
        { "primeiroNome", "Q" },
        { "primeiroNome", new string('Á', 30) },
        { "sobrenome", "Z" },
        { "sobrenome", new string('É', 30) },
        { "sobrenome", string.Concat(Enumerable.Repeat("A\u0301", 30)) },
        { "telefoneCelular", "+5511987654321" },
        { "email", new string('b', 38) + "@example.com" },
        { "senha", "Brisa!7CactoSol" },
        { "senha", "Brisa!7" + new string('x', 18) }
    };

    [Theory]
    [MemberData(nameof(ValidBoundaries))]
    public async Task Valid_boundary_registers_one_account(string field, string value)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new FinanceNowApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var payload = RegistrationTestSupport.ValidPayload();
        payload[field] = value;
        var initialCount = await RegistrationTestSupport.CountAsync(database, cancellationToken: cancellationToken);

        using var response = await RegistrationTestSupport.PostAsync(client, payload, cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(initialCount + 1, await RegistrationTestSupport.CountAsync(database, cancellationToken: cancellationToken));
    }

    private static void AssertNoInputValues(JsonElement element, IEnumerable<string> values)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                    AssertNoInputValues(property.Value, values);
                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                    AssertNoInputValues(item, values);
                break;
            case JsonValueKind.String:
                foreach (var value in values)
                    Assert.DoesNotContain(value, element.GetString()!, StringComparison.OrdinalIgnoreCase);
                break;
        }
    }
}
