using FinanceNow.Domain.Transactions;

namespace FinanceNow.Application.Abstractions;

public interface ITransactionRepository
{
    Task AddAsync(FinancialTransaction transaction, CancellationToken cancellationToken = default);
    Task<FinancialTransaction?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
}
