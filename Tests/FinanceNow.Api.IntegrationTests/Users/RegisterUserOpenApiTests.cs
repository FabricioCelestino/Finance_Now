using System.Net;
using System.Text.Json;
using Xunit;

namespace FinanceNow.Api.IntegrationTests.Users;

public sealed class RegisterUserOpenApiTests
{
    private const string ConnectionString = "Server=localhost,1;Database=FinanceNowContractTests;Integrated Security=true;Connect Timeout=1";
    private static readonly string[] RequestFields = ["primeiroNome", "sobrenome", "telefoneCelular", "email", "senha"];

    [Fact]
    public async Task Published_openapi_matches_registration_contract()
    {
        using var factory = new FinanceNowApiFactory(ConnectionString);
        using var client = factory.CreateClient();
        var cancellationToken = TestContext.Current.CancellationToken;

        using var response = await client.GetAsync("/openapi/v1.json", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var root = document.RootElement;
        Assert.StartsWith("3.1.", root.GetProperty("openapi").GetString());
        var paths = root.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/api/usuarios", out var userPath),
            "O documento publicado deve incluir /api/usuarios.");
        var operation = userPath.GetProperty("post");
        Assert.Equal("CadastrarUsuario", operation.GetProperty("operationId").GetString());
        var request = operation.GetProperty("requestBody");
        Assert.True(request.GetProperty("required").GetBoolean());
        AssertMediaType(request, "application/json");
        var input = ReadSchema(root, request, "application/json");
        Assert.False(input.GetProperty("additionalProperties").GetBoolean());
        var fields = input.GetProperty("properties");
        Assert.Equal(RequestFields.Order(), fields.EnumerateObject().Select(property => property.Name).Order());
        Assert.Equal(RequestFields.Order(), input.GetProperty("required").EnumerateArray().Select(item => item.GetString()!).Order());
        foreach (var field in RequestFields)
            Assert.Equal("string", FindSchemaProperty(root, fields.GetProperty(field), "type").GetString());
        Assert.True(FindSchemaProperty(root, fields.GetProperty("senha"), "writeOnly").GetBoolean());
        Assert.Equal(15, FindSchemaProperty(root, fields.GetProperty("senha"), "minLength").GetInt32());
        Assert.Equal(25, FindSchemaProperty(root, fields.GetProperty("senha"), "maxLength").GetInt32());
        Assert.Equal(1, FindSchemaProperty(root, fields.GetProperty("email"), "minLength").GetInt32());
        Assert.Equal(50, FindSchemaProperty(root, fields.GetProperty("email"), "maxLength").GetInt32());
        Assert.Equal(14, FindSchemaProperty(root, fields.GetProperty("telefoneCelular"), "minLength").GetInt32());
        Assert.Equal(14, FindSchemaProperty(root, fields.GetProperty("telefoneCelular"), "maxLength").GetInt32());
        Assert.Equal(@"^\+55[0-9]{11}$", FindSchemaProperty(root, fields.GetProperty("telefoneCelular"), "pattern").GetString());

        var responses = operation.GetProperty("responses");
        Assert.Equal(["201", "400", "415", "500"], responses.EnumerateObject().Select(response => response.Name).Order());
        var created = responses.GetProperty("201");
        AssertMediaType(created, "application/json");
        var location = created.GetProperty("headers").GetProperty("Location");
        Assert.True(location.GetProperty("required").GetBoolean());
        var locationSchema = location.GetProperty("schema");
        Assert.Equal("string", locationSchema.GetProperty("type").GetString());
        Assert.Equal("uri-reference", locationSchema.GetProperty("format").GetString());
        var output = ReadSchema(root, created, "application/json");
        Assert.False(output.GetProperty("additionalProperties").GetBoolean());
        Assert.Equal("id", Assert.Single(output.GetProperty("required").EnumerateArray()).GetString());
        var outputFields = output.GetProperty("properties");
        Assert.Single(outputFields.EnumerateObject());
        Assert.Equal("uuid", FindSchemaProperty(root, outputFields.GetProperty("id"), "format").GetString());

        foreach (var status in new[] { "400", "415", "500" })
        {
            var error = responses.GetProperty(status);
            AssertMediaType(error, "application/problem+json");
            var problem = ReadSchema(root, error, "application/problem+json");
            var members = ReadProperties(root, problem);
            foreach (var name in new[] { "type", "title", "status" })
                Assert.Contains(name, members.Keys);
            Assert.Equal(status, FindSchemaProperty(root, members["status"], "const").GetRawText());
            var expectedRequired = status == "400" ? new[] { "errors", "status", "title", "type" } : ["status", "title", "type"];
            Assert.Equal(expectedRequired, FindSchemaProperty(root, problem, "required").EnumerateArray()
                .Select(item => item.GetString()).Order());

            if (status == "400")
            {
                Assert.Equal(1, members["errors"].GetProperty("minProperties").GetInt32());
                var publicFields = members["errors"].GetProperty("propertyNames").GetProperty("enum");
                Assert.Equal(RequestFields.Append("body").Order(), publicFields.EnumerateArray().Select(item => item.GetString()).Order());
                var messages = FindSchemaProperty(root, members["errors"], "additionalProperties");
                Assert.Equal(1, messages.GetProperty("minItems").GetInt32());
                var items = FindSchemaProperty(root, messages, "items");
                Assert.Equal("string", FindSchemaProperty(root, items, "type").GetString());
            }
        }
    }

    private static void AssertMediaType(JsonElement message, string expected)
    {
        Assert.Equal(expected, Assert.Single(message.GetProperty("content").EnumerateObject()).Name);
    }

    private static JsonElement ReadSchema(JsonElement root, JsonElement message, string mediaType) =>
        ResolveReference(root, message.GetProperty("content").GetProperty(mediaType).GetProperty("schema"));

    private static JsonElement ResolveReference(JsonElement root, JsonElement schema)
    {
        if (!schema.TryGetProperty("$ref", out var reference))
            return schema;

        var path = reference.GetString()!;
        const string prefix = "#/components/schemas/";
        Assert.StartsWith(prefix, path);
        return root.GetProperty("components").GetProperty("schemas").GetProperty(path[prefix.Length..]);
    }

    private static JsonElement FindSchemaProperty(JsonElement root, JsonElement schema, string name)
    {
        schema = ResolveReference(root, schema);
        if (schema.TryGetProperty(name, out var property))
            return property;

        if (schema.TryGetProperty("allOf", out var parts))
        {
            foreach (var part in parts.EnumerateArray())
            {
                var resolved = ResolveReference(root, part);
                if (resolved.TryGetProperty(name, out property))
                    return property;
            }
        }

        throw new InvalidOperationException($"Propriedade '{name}' ausente no esquema OpenAPI.");
    }

    private static Dictionary<string, JsonElement> ReadProperties(JsonElement root, JsonElement schema)
    {
        schema = ResolveReference(root, schema);
        var properties = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        if (schema.TryGetProperty("allOf", out var parts))
        {
            foreach (var part in parts.EnumerateArray())
            {
                foreach (var (name, member) in ReadProperties(root, part))
                    properties[name] = member;
            }
        }

        if (schema.TryGetProperty("properties", out var members))
        {
            foreach (var member in members.EnumerateObject())
                properties[member.Name] = member.Value;
        }

        return properties;
    }
}
