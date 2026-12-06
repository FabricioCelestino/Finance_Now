using System.Text;
using FinanceNow.Api.Errors;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Net.Http.Headers;

namespace FinanceNow.Api.Contracts.Users;

internal static class RegistrationRequestMedia
{
    public static Task EnforceAsync(HttpContext context, RequestDelegate next)
    {
        if (!RegistrationProblems.IsRegistrationRequest(context))
            return next(context);

        var contentType = context.Request.ContentType;
        if (MediaTypeHeaderValue.TryParse(contentType, out var mediaType) &&
            string.Equals(mediaType.MediaType.Value, RegisterUserRequest.MediaType, StringComparison.OrdinalIgnoreCase) &&
            HasSupportedEncoding(mediaType))
            return next(context);

        var hasNoBody = string.IsNullOrEmpty(contentType) &&
                        context.Features.Get<IHttpRequestBodyDetectionFeature>()?.CanHaveBody == false;
        var problem = hasNoBody ? RegistrationProblems.UnreadableBody() : RegistrationProblems.UnsupportedMediaTypeProblem();
        return RegistrationProblems.WriteAsync(context, problem, context.RequestAborted);
    }

    private static bool HasSupportedEncoding(MediaTypeHeaderValue mediaType) =>
        !mediaType.Charset.HasValue ||
        (mediaType.Encoding is Encoding encoding &&
         (encoding.CodePage == Encoding.UTF8.CodePage || encoding.CodePage == Encoding.Unicode.CodePage));
}
