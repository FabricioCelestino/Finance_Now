using System.Text.Json;
using System.Text.Json.Serialization;
using System.Globalization;
using FinanceNow.Api.Errors;
using FinanceNow.Api.Contracts.Categories;
using FinanceNow.Api.Contracts.Transactions;
using FinanceNow.Api.Contracts.Users;
using FinanceNow.Api.Controllers;
using FinanceNow.Application.Categories;
using FinanceNow.Application.Transactions;
using FinanceNow.Application.Users;
using FinanceNow.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainValidationExceptionHandler>();
builder.Services.AddExceptionHandler<SafeExceptionHandler>();
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = false;
        options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
        options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        var defaultResponse = options.InvalidModelStateResponseFactory;
        options.InvalidModelStateResponseFactory = context =>
            context.ActionDescriptor.AttributeRouteInfo?.Name == UsersController.CreateRouteName
                ? RegistrationProblems.AsJsonResult(RegistrationProblems.UnreadableBody())
                : defaultResponse(context);
    });
builder.Services.AddOpenApi(options =>
{
    options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1;
    options.AddSchemaTransformer((schema, context, _) =>
    {
        if (context.JsonTypeInfo.Type == typeof(CreateTransactionRequest))
        {
            schema.AdditionalPropertiesAllowed = false;
            ConfigureString(schema, "descricao", minimumLength: 1);
            ConfigureAmount(schema, "valor");
            ConfigureType(schema, "tipo");
            ConfigureDate(schema, "dataVencimento");
            ConfigureInteger(schema, "categoriaId", JsonSchemaType.Integer, "int32", 1);
        }
        else if (context.JsonTypeInfo.Type == typeof(TransactionResponse))
        {
            schema.AdditionalPropertiesAllowed = false;
            ConfigureInteger(schema, "id", JsonSchemaType.Integer, "int64", 1);
            ConfigureString(schema, "descricao");
            ConfigureAmount(schema, "valor");
            ConfigureType(schema, "tipo");
            ConfigureDate(schema, "dataVencimento");
        }
        else if (context.JsonTypeInfo.Type == typeof(CategoryResponse))
        {
            schema.AdditionalPropertiesAllowed = false;
            ConfigureInteger(schema, "id", JsonSchemaType.Integer, "int32", 1);
            ConfigureString(schema, "descricao");
            ConfigureType(schema, "tipo");
        }
        else if (context.JsonTypeInfo.Type == typeof(RegisterUserRequest))
        {
            RegistrationOpenApi.ConfigureRequest(schema);
        }
        else if (context.JsonTypeInfo.Type == typeof(UserCreatedResponse))
        {
            RegistrationOpenApi.RequireAllProperties(schema);
        }
        else if (context.JsonTypeInfo.Type == typeof(ProblemDetails) ||
                 context.JsonTypeInfo.Type == typeof(ValidationProblemDetails))
        {
            ConfigureString(schema, "type", format: "uri-reference");
            ConfigureString(schema, "title");
            ConfigureOptionalInteger(schema, "status", "int32");
            ConfigureString(schema, "detail");
            ConfigureString(schema, "instance", format: "uri-reference");
        }

        return Task.CompletedTask;
    });

    options.AddOperationTransformer((operation, context, _) =>
    {
        if (context.Description.ActionDescriptor.AttributeRouteInfo?.Name == UsersController.CreateRouteName)
        {
            RegistrationOpenApi.ConfigureOperation(operation);
        }

        if (context.Description.HttpMethod == HttpMethods.Post &&
            context.Description.RelativePath == "api/transacoes" &&
            operation.Responses is not null &&
            operation.Responses.TryGetValue(StatusCodes.Status201Created.ToString(), out var created) &&
            created is OpenApiResponse createdResponse)
        {
            operation.RequestBody?.Content?.Remove("application/*+json");
            createdResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
            createdResponse.Headers["Location"] = new OpenApiHeader
            {
                Description = "URI do recurso criado, consultável por GET.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "uri-reference" }
            };
        }

        return Task.CompletedTask;
    });
});
builder.Services.AddScoped<CreateFinancialTransactionHandler>();
builder.Services.AddScoped<GetFinancialTransactionByIdHandler>();
builder.Services.AddScoped<ListCategoriesQueryHandler>();
builder.Services.AddScoped<RegisterUserHandler>();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();
app.UseExceptionHandler();
app.Use(RegistrationRequestMedia.EnforceAsync);
app.MapOpenApi();
app.MapControllers();
app.Run();

static void ConfigureString(
    OpenApiSchema schema,
    string propertyName,
    int? minimumLength = null,
    string? format = null)
{
    if (schema.Properties?[propertyName] is not OpenApiSchema property)
        return;

    property.Type = JsonSchemaType.String;
    property.MinLength = minimumLength;
    property.Format = format;
}

static void ConfigureOptionalInteger(OpenApiSchema schema, string propertyName, string format)
{
    if (schema.Properties?[propertyName] is not OpenApiSchema property)
        return;

    property.Type = JsonSchemaType.Integer;
    property.Format = format;
    property.Pattern = null;
}

static void ConfigureAmount(OpenApiSchema schema, string propertyName)
{
    if (schema.Properties?[propertyName] is not OpenApiSchema property)
        return;

    property.Type = JsonSchemaType.Number;
    property.Format = null;
    property.Pattern = null;
    property.Minimum = null;
    property.ExclusiveMinimum = 0m.ToString(CultureInfo.InvariantCulture);
    property.Maximum = 9999999999999999.99m.ToString(CultureInfo.InvariantCulture);
    property.MultipleOf = 0.01m;
}

static void ConfigureType(OpenApiSchema schema, string propertyName)
{
    if (schema.Properties?[propertyName] is not OpenApiSchema property)
        return;

    property.Type = JsonSchemaType.String;
    property.Enum = ["receita", "despesa"];
}

static void ConfigureDate(OpenApiSchema schema, string propertyName)
{
    if (schema.Properties?[propertyName] is not OpenApiSchema property)
        return;

    property.Type = JsonSchemaType.String;
    property.Format = "date";
}

static void ConfigureInteger(
    OpenApiSchema schema,
    string propertyName,
    JsonSchemaType type,
    string format,
    decimal minimum)
{
    if (schema.Properties?[propertyName] is not OpenApiSchema property)
        return;

    property.Type = type;
    property.Format = format;
    property.Pattern = null;
    property.Minimum = minimum.ToString(CultureInfo.InvariantCulture);
}

public partial class Program;
