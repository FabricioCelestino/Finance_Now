using FinanceNow.Application.Abstractions;
using FinanceNow.Application.Transactions;
using FinanceNow.Domain;
using FinanceNow.Domain.Categories;
using FinanceNow.Domain.Transactions;
using Xunit;

namespace FinanceNow.UnitTests.Application.Transactions;

public class CreateFinancialTransactionHandlerTests
{
    private static CreateFinancialTransactionCommand ValidCommand =>
        new("Salário de novembro", 5000m, new DateOnly(2026, 11, 30), TransactionType.Receita, 3);

    public static TheoryData<string, CreateFinancialTransactionCommand> InvalidCommands => new()
    {
        { "missing description", ValidCommand with { Description = null } },
        { "empty description", ValidCommand with { Description = "" } },
        { "whitespace description", ValidCommand with { Description = " \t\n" } },
        { "missing amount", ValidCommand with { Amount = null } },
        { "zero amount", ValidCommand with { Amount = 0m } },
        { "negative amount", ValidCommand with { Amount = -0.01m } },
        { "amount exceeds decimal(18,2)", ValidCommand with { Amount = 10000000000000000m } },
        { "three fractional digits", ValidCommand with { Amount = 1.234m } },
        { "excess scale with trailing zero", ValidCommand with { Amount = 1.230m } },
        { "missing due date", ValidCommand with { DueDate = null } },
        { "missing type", ValidCommand with { Type = null } },
        { "zero enum type", ValidCommand with { Type = (TransactionType)0 } },
        { "undefined enum type", ValidCommand with { Type = (TransactionType)99 } },
        { "missing category", ValidCommand with { CategoryId = null } },
        { "zero category", ValidCommand with { CategoryId = 0 } },
        { "negative category", ValidCommand with { CategoryId = -1 } },
        { "unknown category", ValidCommand with { CategoryId = 999 } },
        { "expense category for revenue", ValidCommand with { CategoryId = 8 } },
        { "revenue category for expense", ValidCommand with { Type = TransactionType.Despesa } }
    };

    [Theory]
    [MemberData(nameof(InvalidCommands))]
    public async Task EveryValidationFailureOccursBeforeAnyPersistence(
        string scenario, CreateFinancialTransactionCommand command)
    {
        var categories = new FakeCategoryRepository();
        var transactions = new RecordingTransactionRepository();
        var handler = new CreateFinancialTransactionHandler(categories, transactions);

        await Assert.ThrowsAsync<DomainValidationException>(() => handler.HandleAsync(command, TestContext.Current.CancellationToken));

        Assert.True(transactions.AddCalls == 0, $"Validation case '{scenario}' must not call persistence.");
        Assert.Empty(transactions.Saved);
    }

    [Theory]
    [InlineData(TransactionType.Receita, 3)]
    [InlineData(TransactionType.Despesa, 8)]
    public async Task ValidTransactionIsPersistedExactlyOnceAndReturned(TransactionType type, int categoryId)
    {
        var categories = new FakeCategoryRepository();
        var transactions = new RecordingTransactionRepository();
        var handler = new CreateFinancialTransactionHandler(categories, transactions);
        var command = ValidCommand with { Type = type, CategoryId = categoryId };

        var result = await handler.HandleAsync(command, TestContext.Current.CancellationToken);

        Assert.Equal(1, transactions.AddCalls);
        Assert.Same(result, Assert.Single(transactions.Saved));
        Assert.Equal(command.Description, result.Description);
        Assert.Equal(command.Amount!.Value, result.Amount);
        Assert.Equal(command.DueDate!.Value, result.DueDate);
        Assert.Equal(type, result.Type);
        Assert.Equal(categoryId, result.CategoryId);
    }

    [Fact]
    public async Task MaximumRepresentableAmountIsPassedToPersistenceWithoutRounding()
    {
        var transactions = new RecordingTransactionRepository();
        var handler = new CreateFinancialTransactionHandler(new FakeCategoryRepository(), transactions);

        var result = await handler.HandleAsync(ValidCommand with { Amount = 9999999999999999.99m }, TestContext.Current.CancellationToken);

        Assert.Equal(9999999999999999.99m, result.Amount);
        Assert.Equal(9999999999999999.99m, Assert.Single(transactions.Saved).Amount);
        Assert.Equal(1, transactions.AddCalls);
    }

    [Fact]
    public async Task CancellationTokenIsForwardedToBothRepositories()
    {
        using var cancellation = new CancellationTokenSource();
        var categories = new FakeCategoryRepository();
        var transactions = new RecordingTransactionRepository();
        var handler = new CreateFinancialTransactionHandler(categories, transactions);

        await handler.HandleAsync(ValidCommand, cancellation.Token);

        Assert.Equal(cancellation.Token, categories.LastCancellationToken);
        Assert.Equal(cancellation.Token, transactions.LastCancellationToken);
    }

    [Fact]
    public async Task PersistenceFailureIsNotReportedAsSuccessfulCreation()
    {
        var failure = new InvalidOperationException("Simulated storage failure");
        var transactions = new RecordingTransactionRepository { Failure = failure };
        var handler = new CreateFinancialTransactionHandler(new FakeCategoryRepository(), transactions);

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(ValidCommand, TestContext.Current.CancellationToken));

        Assert.Same(failure, actual);
        Assert.Equal(1, transactions.AddCalls);
        Assert.Empty(transactions.Saved);
    }

    private sealed class FakeCategoryRepository : ICategoryRepository
    {
        private readonly Category[] _categories =
        [
            new(3, "Salário", TransactionType.Receita),
            new(8, "Alimentação", TransactionType.Despesa)
        ];

        public CancellationToken LastCancellationToken { get; private set; }

        public Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            LastCancellationToken = cancellationToken;
            return Task.FromResult(_categories.SingleOrDefault(category => category.Id == id));
        }

        public Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Category>>(_categories);
    }

    private sealed class RecordingTransactionRepository : ITransactionRepository
    {
        public int AddCalls { get; private set; }
        public List<FinancialTransaction> Saved { get; } = [];
        public Exception? Failure { get; init; }
        public CancellationToken LastCancellationToken { get; private set; }

        public Task AddAsync(FinancialTransaction transaction, CancellationToken cancellationToken = default)
        {
            AddCalls++;
            LastCancellationToken = cancellationToken;
            if (Failure is not null)
            {
                return Task.FromException(Failure);
            }

            Saved.Add(transaction);
            return Task.CompletedTask;
        }

        public Task<FinancialTransaction?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Saved.SingleOrDefault(transaction => transaction.Id == id));
    }
}
