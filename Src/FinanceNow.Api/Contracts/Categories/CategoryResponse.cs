using FinanceNow.Domain.Categories;
using FinanceNow.Domain.Transactions;

namespace FinanceNow.Api.Contracts.Categories;

public sealed record CategoryResponse(int Id, string Descricao, string Tipo)
{
    public static CategoryResponse From(Category category) =>
        new(category.Id, category.Description, ToWireValue(category.Type));

    private static string ToWireValue(TransactionType type) => type switch
    {
        TransactionType.Receita => "receita",
        TransactionType.Despesa => "despesa",
        _ => throw new InvalidOperationException("Tipo de transação inválido.")
    };
}
