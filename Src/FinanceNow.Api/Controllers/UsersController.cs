using FinanceNow.Api.Contracts.Users;
using FinanceNow.Api.Errors;
using FinanceNow.Application.Users;
using Microsoft.AspNetCore.Mvc;

namespace FinanceNow.Api.Controllers;

[ApiController]
[Route(RegistrationProblems.Route)]
[Consumes(RegisterUserRequest.MediaType)]
public sealed class UsersController(RegisterUserHandler handler) : ControllerBase
{
    internal const string CreateRouteName = "CadastrarUsuario";

    [HttpPost(Name = CreateRouteName)]
    [ProducesResponseType<UserCreatedResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, RegistrationProblems.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType, RegistrationProblems.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, RegistrationProblems.ContentType)]
    public async Task<ActionResult<UserCreatedResponse>> Create(
        [FromBody] RegisterUserRequest request,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);
        if (result.UserId is not Guid userId)
            return RegistrationProblems.Invalid(result.Errors);

        return Created($"{Request.PathBase}{RegistrationProblems.Route}/{userId:D}", new UserCreatedResponse(userId));
    }
}
