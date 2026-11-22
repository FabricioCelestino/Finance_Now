using FinanceNow.Api.Contracts.Transactions;
using FinanceNow.Application.Transactions;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace FinanceNow.Api.Controllers;

[ApiController]
[Route("api/transacoes")]
[Consumes("application/json")]
[Produces("application/json")]
public sealed class TransactionsController(
    CreateFinancialTransactionHandler createHandler,
    GetFinancialTransactionByIdHandler getHandler) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public async Task<ActionResult<TransactionResponse>> Create(
        [FromBody] CreateTransactionRequest request,
        CancellationToken cancellationToken)
    {
        var transaction = await createHandler.HandleAsync(request.ToCommand(), cancellationToken);
        var response = TransactionResponse.From(transaction);
        return CreatedAtAction(nameof(GetById), new { id = transaction.Id }, response);
    }

    [HttpGet("{id:long}", Name = "GetFinancialTransactionById")]
    [ProducesResponseType<TransactionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    public async Task<ActionResult<TransactionResponse>> GetById(
        [Range(1, long.MaxValue)] long id,
        CancellationToken cancellationToken)
    {
        var transaction = await getHandler.HandleAsync(id, cancellationToken);
        if (transaction is null)
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Transação não encontrada.");

        return Ok(TransactionResponse.From(transaction));
    }
}
