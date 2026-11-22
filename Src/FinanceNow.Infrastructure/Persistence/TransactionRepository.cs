using FinanceNow.Application.Abstractions;
using FinanceNow.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace FinanceNow.Infrastructure.Persistence;

internal sealed class TransactionRepository(FinanceNowDbContext context) : ITransactionRepository
{
    public async Task AddAsync(
        FinancialTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        context.Attach(transaction.Category);
        context.FinancialTransactions.Add(transaction);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task<FinancialTransaction?> GetByIdAsync(
        long id,
        CancellationToken cancellationToken = default) =>
        context.FinancialTransactions
            .AsNoTracking()
            .Include(transaction => transaction.Category)
            .SingleOrDefaultAsync(transaction => transaction.Id == id, cancellationToken);
}
