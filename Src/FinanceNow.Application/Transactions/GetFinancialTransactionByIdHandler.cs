using FinanceNow.Application.Abstractions;
using FinanceNow.Domain.Transactions;

namespace FinanceNow.Application.Transactions;

public sealed class GetFinancialTransactionByIdHandler(ITransactionRepository transactions)
{
    public Task<FinancialTransaction?> HandleAsync(long id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            return Task.FromResult<FinancialTransaction?>(null);

        return transactions.GetByIdAsync(id, cancellationToken);
    }
}
