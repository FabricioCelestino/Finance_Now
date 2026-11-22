using FinanceNow.Domain.Transactions;

namespace FinanceNow.Application.Transactions;

public sealed record CreateFinancialTransactionCommand(
    string? Description, decimal? Amount, DateOnly? DueDate, TransactionType? Type, int? CategoryId);
