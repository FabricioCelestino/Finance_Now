using System.Globalization;
using System.Text.Json;
using FinanceNow.Api.Errors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

namespace FinanceNow.Api.Contracts.Users;

internal static class RegistrationOpenApi
{
    public static void ConfigureRequest(OpenApiSchema schema)
    {
        RequireAllProperties(schema);
        var properties = schema.Properties!;
        const string nameDescription = "De 1 a 30 letras após NFC, inclusive acentuadas.";
        StringProperty(properties, "primeiroNome", nameDescription);
        StringProperty(properties, "sobrenome", nameDescription);

        var phone = StringProperty(properties, "telefoneCelular", "DDI +55, DDD brasileiro válido e nove dígitos locais de celular.");
        phone.MinLength = 14;
        phone.MaxLength = 14;
        phone.Pattern = @"^\+55[0-9]{11}$";

        var email = StringProperty(properties, "email", "Endereço sintaticamente válido sem espaços em branco e único sem distinção de caixa.");
        email.MinLength = 1;
        email.MaxLength = 50;

        var password = StringProperty(properties, "senha",
            "Exige maiúscula, minúscula, algarismo e pontuação ou símbolo. Espaço em branco é inválido. " +
            "Comparar primeiro nome e sobrenome como trechos contíguos, ignorando caixa e acentos.");
        password.MinLength = 15;
        password.MaxLength = 25;
        password.WriteOnly = true;
    }

    public static void RequireAllProperties(OpenApiSchema schema)
    {
        schema.AdditionalPropertiesAllowed = false;
        schema.Required = new HashSet<string>(schema.Properties!.Keys, StringComparer.Ordinal);
    }

    public static void ConfigureOperation(OpenApiOperation operation)
    {
        operation.Summary = "Cria uma conta de usuário.";
        operation.RequestBody!.Content!.Remove("application/*+json");

        var responses = operation.Responses!;
        var created = (OpenApiResponse)responses["201"];
        created.Description = "Conta criada.";
        created.Headers = new Dictionary<string, IOpenApiHeader>
        {
            ["Location"] = new OpenApiHeader
            {
                Required = true,
                Description = "URI relativa de identificação da conta no formato /api/usuarios/{id}.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uri-reference" }
            }
        };

        var problem = responses["415"].Content![RegistrationProblems.ContentType].Schema!;
        ConfigureError(responses, problem,
            RegistrationProblems.ValidationProblem(new Dictionary<string, string[]> { ["email"] = ["E-mail já cadastrado."] }),
            "Cadastro inválido, corpo malformado ou e-mail já cadastrado.", ErrorMessages());
        ConfigureError(responses, problem, RegistrationProblems.UnsupportedMediaTypeProblem(),
            "Tipo de mídia incompatível. Envie application/json.");
        ConfigureError(responses, problem, SafeExceptionHandler.CreateProblem(isRegistration: true),
            "Falha inesperada com mensagem genérica. A resposta usa application/problem+json mesmo quando " +
            "o cabeçalho Accept solicita um tipo incompatível, como text/plain.");
    }

    private static OpenApiSchema StringProperty(
        IDictionary<string, IOpenApiSchema> properties, string name, string description)
    {
        var property = (OpenApiSchema)properties[name];
        property.Type = JsonSchemaType.String;
        property.Description = description;
        return property;
    }

    private static void ConfigureError(OpenApiResponses responses, IOpenApiSchema problem, ProblemDetails example,
        string description, OpenApiSchema? errors = null)
    {
        var status = example.Status!.Value;
        var response = (OpenApiResponse)responses[status.ToString(CultureInfo.InvariantCulture)];
        response.Description = description;

        var required = new HashSet<string>(StringComparer.Ordinal) { "type", "title", "status" };
        var properties = new Dictionary<string, IOpenApiSchema>
        {
            ["status"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Integer,
                // OpenApiSchema.Const serializes as a string. The contract requires a JSON number.
                Extensions = new Dictionary<string, IOpenApiExtension> { ["const"] = new JsonNodeExtension(status) }
            }
        };
        if (errors is not null)
        {
            required.Add("errors");
            properties["errors"] = errors;
        }

        var media = (OpenApiMediaType)response.Content![RegistrationProblems.ContentType];
        media.Schema = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            AllOf = [problem],
            Required = required,
            Properties = properties
        };
        media.Example = JsonSerializer.SerializeToNode(example, example.GetType());
    }

    private static OpenApiSchema ErrorMessages() => new()
    {
        Type = JsonSchemaType.Object,
        MinProperties = 1,
        PropertyNames = new OpenApiSchema { Enum = ["primeiroNome", "sobrenome", "telefoneCelular", "email", "senha", "body"] },
        AdditionalProperties = new OpenApiSchema
        {
            Type = JsonSchemaType.Array,
            MinItems = 1,
            Items = new OpenApiSchema { Type = JsonSchemaType.String }
        },
        Description = "body identifica um erro geral no JSON ou no formato da entrada."
    };
}
