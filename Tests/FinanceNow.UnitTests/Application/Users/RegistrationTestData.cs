using FinanceNow.Application.Abstractions;
using FinanceNow.Application.Users;
using Xunit;

namespace FinanceNow.UnitTests.Application.Users;

internal static class RegistrationTestData
{
    internal static RegisterUserCommand ValidCommand(
        string? firstName = "Marina",
        string? lastName = "Costa",
        string? phoneNumber = "+5511987654321",
        string? email = "marina@example.com",
        string? password = "Vento!Cacto3Sol") =>
        new(firstName, lastName, phoneNumber, email, password);

    internal static RegisterUserCommand WithField(string field, string? value) =>
        field switch
        {
            "primeiroNome" => ValidCommand(firstName: value),
            "sobrenome" => ValidCommand(lastName: value),
            "telefoneCelular" => ValidCommand(phoneNumber: value),
            "email" => ValidCommand(email: value),
            "senha" => ValidCommand(password: value),
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, null)
        };

    internal static async Task AssertInvalidAsync(RegisterUserCommand command, string field)
    {
        var store = new RecordingUserRegistrationStore();
        var handler = new RegisterUserHandler(store);

        var result = await handler.HandleAsync(command, TestContext.Current.CancellationToken);

        Assert.Null(result.UserId);
        Assert.Empty(store.Calls);
        var error = Assert.Single(result.Errors);
        Assert.Equal(field, error.Key);
        Assert.NotEmpty(error.Value);
        Assert.All(error.Value, message => Assert.False(string.IsNullOrWhiteSpace(message)));
    }

    internal static async Task AssertAcceptedAsync(RegisterUserCommand command)
    {
        var store = new RecordingUserRegistrationStore();
        var handler = new RegisterUserHandler(store);

        var result = await handler.HandleAsync(command, TestContext.Current.CancellationToken);

        Assert.Equal(store.UserId, result.UserId);
        Assert.Empty(result.Errors);
        Assert.Single(store.Calls);
    }
}

internal sealed class RecordingUserRegistrationStore : IUserRegistrationStore
{
    internal List<(RegisterUserCommand Command, CancellationToken CancellationToken)> Calls { get; } = [];
    internal Guid? UserId { get; init; } = Guid.NewGuid();

    public Task<Guid?> CreateAsync(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        Calls.Add((command, cancellationToken));
        return Task.FromResult(UserId);
    }
}
