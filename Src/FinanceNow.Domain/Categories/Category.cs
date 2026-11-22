using FinanceNow.Domain.Transactions;

namespace FinanceNow.Domain.Categories;

public sealed class Category
{
    private Category() { }

    public Category(int id, string? description, TransactionType type)
    {
        if (id <= 0)
            throw new DomainValidationException("categoriaId", "A categoria deve possuir um identificador válido.");
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainValidationException("categoria", "A descrição da categoria é obrigatória.");
        if (type is not TransactionType.Receita and not TransactionType.Despesa)
            throw new DomainValidationException("categoria", "O tipo da categoria é inválido.");

        Id = id;
        Description = description;
        Type = type;
    }

    public int Id { get; private set; }
    public string Description { get; private set; } = "";
    public TransactionType Type { get; private set; }
}
