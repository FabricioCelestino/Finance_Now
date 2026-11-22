using FinanceNow.Api.Contracts.Categories;
using FinanceNow.Application.Categories;
using Microsoft.AspNetCore.Mvc;

namespace FinanceNow.Api.Controllers;

[ApiController]
[Route("api/categorias")]
[Produces("application/json")]
public sealed class CategoriesController(ListCategoriesQueryHandler handler) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CategoryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> List(CancellationToken cancellationToken)
    {
        var categories = await handler.HandleAsync(cancellationToken);
        return Ok(categories.Select(CategoryResponse.From).ToArray());
    }
}
