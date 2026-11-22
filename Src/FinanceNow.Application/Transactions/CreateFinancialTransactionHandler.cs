using FinanceNow.Application.Abstractions;
using FinanceNow.Domain.Transactions;

namespace FinanceNow.Application.Transactions;

public sealed class CreateFinancialTransactionHandler
{
    private readonly ICategoryRepository categories;
    private readonly ITransactionRepository transactions;

    public CreateFinancialTransactionHandler(ICategoryRepository categories, ITransactionRepository transactions)
    {
        this.categories = categories;
        this.transactions = transactions;
    }

    public async Task<FinancialTransaction> HandleAsync(
        CreateFinancialTransactionCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.CategoryId is null or <= 0)
            throw new Domain.DomainValidationException("categoriaId", "A categoria é obrigatória.");

        var category = await categories.GetByIdAsync(command.CategoryId.Value, cancellationToken);
        if (category is null)
            throw new Domain.DomainValidationException("categoriaId", "A categoria informada não existe.");

        var transaction = new FinancialTransaction(
            command.Description,
            command.Amount ?? 0m,
            command.DueDate,
            command.Type ?? default,
            category);

        await transactions.AddAsync(transaction, cancellationToken);
        return transaction;
    }
}
