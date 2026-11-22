using FinanceNow.Api.Contracts.Categories;
using FinanceNow.Domain.Transactions;

namespace FinanceNow.Api.Contracts.Transactions;

public sealed record TransactionResponse(
    long Id,
    string Descricao,
    decimal Valor,
    string Tipo,
    DateOnly DataVencimento,
    CategoryResponse Categoria)
{
    public static TransactionResponse From(FinancialTransaction transaction) => new(
        transaction.Id,
        transaction.Description,
        transaction.Amount,
        transaction.Type == TransactionType.Receita ? "receita" : "despesa",
        transaction.DueDate,
        CategoryResponse.From(transaction.Category));
}
