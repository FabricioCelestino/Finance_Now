using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace FinanceNow.Api.Errors;

public sealed class SafeExceptionHandler(
    ILogger<SafeExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(
            "Falha inesperada ao processar {Method} {Path}. Tipo: {ExceptionType}; HResult: {HResult}; StackTrace: {StackTrace}",
            httpContext.Request.Method,
            httpContext.Request.Path,
            exception.GetType().FullName,
            exception.HResult,
            exception.StackTrace);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        var isRegistration = RegistrationProblems.IsRegistrationRequest(httpContext);
        var problem = CreateProblem(isRegistration);

        if (await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem
        }))
            return true;

        if (!isRegistration)
            return false;

        await RegistrationProblems.WriteAsync(httpContext, problem, cancellationToken);
        return true;
    }

    internal static ProblemDetails CreateProblem(bool isRegistration) => new()
    {
        Status = StatusCodes.Status500InternalServerError,
        Title = "Não foi possível concluir a operação.",
        Type = isRegistration ? RegistrationProblems.InternalErrorType : null
    };
}
