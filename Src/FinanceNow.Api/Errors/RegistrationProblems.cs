using Microsoft.AspNetCore.Mvc;

namespace FinanceNow.Api.Errors;

internal static class RegistrationProblems
{
    public const string Route = "/api/usuarios";
    public const string ContentType = "application/problem+json";
    public const string InternalErrorType = "/problems/internal-error";

    public static bool IsRegistrationRequest(HttpContext context) =>
        HttpMethods.IsPost(context.Request.Method) &&
        (context.Request.Path.Equals(new PathString(Route)) ||
         context.Request.Path.Equals(new PathString(Route + "/")));

    public static ValidationProblemDetails UnreadableBody() => ValidationProblem(new Dictionary<string, string[]>
    {
        ["body"] = ["Envie um objeto JSON com os campos do cadastro e os tipos esperados."]
    });

    public static JsonResult Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        AsJsonResult(ValidationProblem(errors));

    public static JsonResult AsJsonResult(ValidationProblemDetails problem) =>
        new(problem)
        {
            StatusCode = problem.Status,
            ContentType = ContentType
        };

    public static ValidationProblemDetails ValidationProblem(IReadOnlyDictionary<string, string[]> errors) =>
        new(new Dictionary<string, string[]>(errors, StringComparer.Ordinal))
        {
            Status = StatusCodes.Status400BadRequest,
            Type = "/problems/invalid-registration",
            Title = "Cadastro inválido."
        };

    public static ProblemDetails UnsupportedMediaTypeProblem() =>
        new()
        {
            Status = StatusCodes.Status415UnsupportedMediaType,
            Type = "/problems/unsupported-media-type",
            Title = "Tipo de mídia incompatível."
        };

    public static Task WriteAsync(HttpContext context, ProblemDetails problem, CancellationToken cancellationToken)
    {
        context.Response.StatusCode = problem.Status!.Value;
        return context.Response.WriteAsJsonAsync(problem, problem.GetType(), options: null, contentType: ContentType, cancellationToken);
    }
}
