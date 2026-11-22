using FinanceNow.Domain;
using FinanceNow.Domain.Categories;
using FinanceNow.Domain.Transactions;
using Xunit;

namespace FinanceNow.UnitTests.Domain.Transactions;

public class FinancialTransactionTests
{
    private static readonly DateOnly ValidDueDate = new(2026, 11, 30);

    [Theory]
    [InlineData(TransactionType.Receita, 3, "Salário")]
    [InlineData(TransactionType.Despesa, 8, "Alimentação")]
    public void ValidTransactionRetainsTheSuppliedBusinessData(
        TransactionType type, int categoryId, string categoryDescription)
    {
        var category = new Category(categoryId, categoryDescription, type);

        var transaction = new FinancialTransaction("Lançamento", 123.45m, ValidDueDate, type, category);

        Assert.Equal("Lançamento", transaction.Description);
        Assert.Equal(123.45m, transaction.Amount);
        Assert.Equal(ValidDueDate, transaction.DueDate);
        Assert.Equal(type, transaction.Type);
        Assert.Equal(categoryId, transaction.CategoryId);
        Assert.Same(category, transaction.Category);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void MissingEmptyOrWhitespaceDescriptionIsRejected(string? description)
    {
        Assert.Throws<DomainValidationException>(() => Create(description: description));
    }

    public static TheoryData<decimal> ValidAmounts => new()
    {
        0.01m,
        1m,
        1.2m,
        1.23m,
        9999999999999999.99m
    };

    [Theory]
    [MemberData(nameof(ValidAmounts))]
    public void PositiveAmountsWithinDecimal18Scale2AreAcceptedExactly(decimal amount)
    {
        var transaction = Create(amount: amount);

        Assert.Equal(amount, transaction.Amount);
    }

    public static TheoryData<decimal> InvalidAmounts => new()
    {
        0m,
        -0.01m,
        -100m,
        10000000000000000m,
        decimal.MaxValue,
        0.001m,
        1.234m,
        1.230m,
        9999999999999999.991m
    };

    [Theory]
    [MemberData(nameof(InvalidAmounts))]
    public void NonpositiveOverflowOrExcessScaleAmountsAreRejectedWithoutRounding(decimal amount)
    {
        Assert.Throws<DomainValidationException>(() => Create(amount: amount));
    }

    [Fact]
    public void MissingDueDateIsRejected()
    {
        Assert.Throws<DomainValidationException>(() =>
            new FinancialTransaction("Salário", 1m, null, TransactionType.Receita, RevenueCategory()));
    }

    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(2000, 2, 29)]
    [InlineData(2024, 2, 29)]
    [InlineData(1999, 12, 31)]
    [InlineData(2099, 12, 31)]
    [InlineData(9999, 12, 31)]
    public void RealCalendarDatesAreAcceptedRegardlessOfWhetherPastOrFuture(int year, int month, int day)
    {
        var dueDate = new DateOnly(year, month, day);

        var transaction = new FinancialTransaction("Salário", 1m, dueDate, TransactionType.Receita, RevenueCategory());

        Assert.Equal(dueDate, transaction.DueDate);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(3)]
    [InlineData(int.MaxValue)]
    public void UndefinedTransactionTypeIsRejected(int type)
    {
        Assert.Throws<DomainValidationException>(() =>
            new FinancialTransaction("Salário", 1m, ValidDueDate, (TransactionType)type, RevenueCategory()));
    }

    [Fact]
    public void MissingCategoryIsRejected()
    {
        Assert.Throws<DomainValidationException>(() =>
            new FinancialTransaction("Salário", 1m, ValidDueDate, TransactionType.Receita, null));
    }

    [Theory]
    [InlineData(TransactionType.Receita, TransactionType.Despesa)]
    [InlineData(TransactionType.Despesa, TransactionType.Receita)]
    public void CategoryOfAnotherTransactionTypeIsRejected(TransactionType transactionType, TransactionType categoryType)
    {
        var category = new Category(1, "Categoria", categoryType);

        Assert.Throws<DomainValidationException>(() =>
            new FinancialTransaction("Lançamento", 1m, ValidDueDate, transactionType, category));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(3)]
    [InlineData(int.MaxValue)]
    public void CategoryCannotHaveAnUndefinedType(int type)
    {
        Assert.Throws<DomainValidationException>(() => new Category(1, "Categoria", (TransactionType)type));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void CategoryCannotHaveAMissingEmptyOrWhitespaceDescription(string? description)
    {
        Assert.Throws<DomainValidationException>(() => new Category(1, description, TransactionType.Receita));
    }

    private static Category RevenueCategory() => new(3, "Salário", TransactionType.Receita);

    private static FinancialTransaction Create(string? description = "Salário", decimal amount = 100m) =>
        new(description, amount, ValidDueDate, TransactionType.Receita, RevenueCategory());
}
