using FinanceNow.Domain.Categories;

namespace FinanceNow.Domain.Transactions;

public sealed class FinancialTransaction
{
    public const decimal MaximumAmount = 9999999999999999.99m;

    private FinancialTransaction() { }

    public FinancialTransaction(
        string? description,
        decimal amount,
        DateOnly? dueDate,
        TransactionType type,
        Category? category)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainValidationException("descricao", "A descrição é obrigatória.");
        if (amount <= 0 || amount > MaximumAmount)
            throw new DomainValidationException("valor", "O valor deve ser positivo e caber em decimal(18,2).");
        if (GetScale(amount) > 2)
            throw new DomainValidationException("valor", "O valor deve possuir no máximo duas casas decimais.");
        if (dueDate is null)
            throw new DomainValidationException("dataVencimento", "A data de vencimento é obrigatória.");
        if (type is not TransactionType.Receita and not TransactionType.Despesa)
            throw new DomainValidationException("tipo", "O tipo deve ser receita ou despesa.");
        if (category is null)
            throw new DomainValidationException("categoriaId", "A categoria é obrigatória.");
        if (category.Type != type)
            throw new DomainValidationException("categoriaId", "A categoria deve possuir o mesmo tipo da transação.");

        Description = description;
        Amount = amount;
        DueDate = dueDate.Value;
        Type = type;
        CategoryId = category.Id;
        Category = category;
    }

    public long Id { get; private set; }
    public string Description { get; private set; } = "";
    public decimal Amount { get; private set; }
    public DateOnly DueDate { get; private set; }
    public TransactionType Type { get; private set; }
    public int CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;

    private static int GetScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;
}
